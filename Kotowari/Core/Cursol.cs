using System.Runtime.CompilerServices;
using System.Text;

namespace Marimo.Kotowari.Core;

/// <summary>一つの入力文書とその読み取り位置を表します。同じ文書を指すカーソルは位置で区別されます。</summary>
public readonly record struct Cursol
{
    /// <summary>
    /// 範囲外の文字読み取りで返すヌル文字（U+0000）。
    /// </summary>
    public const char NullCharacter = '\0';

    /// <summary>同じ文書から派生したカーソルが共有する読み取り元。内容が等しい別文書とは区別します。</summary>
    readonly Document document;

    /// <summary>現在位置の UTF-16 コード単位。初期化したカーソルでは、終端を含む範囲外でヌル文字を返すため、文書中のヌル文字との区別には位置を使います。</summary>
    public char Current => document[Index];

    /// <summary>先頭を 0 とする UTF-16 コード単位での位置。負の移動量で先頭より前に移動することもできます。</summary>
    public int Index { get; private init; }

    /// <summary>現在の解析経路で継承した空白が進めた量。文書と位置の同一性には含めません。</summary>
    int InheritedWhiteSpaceLength { get; init; }

    /// <summary>現在位置以降ではなく、文書全体の文字を返します。</summary>
    public ReadOnlySpan<char> Text => document is null ? default : document.Text;

    /// <summary>新しい文書の先頭に位置するカーソルを作ります。同じ文字列から別々に作った文書は区別されます。</summary>
    /// <param name="text">読み取る文字列。</param>
    public Cursol(string text)
    {
        document = new(text);
        Index = 0;
    }

    /// <summary>元のカーソルを変更せず、同じ文書内を相対移動します。</summary>
    /// <param name="step">現在位置から何文字（UTF-16 コード単位）移動するか。正方向の移動は文書の末尾で止まります。</param>
    /// <returns>移動後のカーソル。</returns>
    public Cursol GoFoward(int step)
        => this with { Index = document.GoFoward(Index, step) };

    /// <summary>同じ文書の同じ位置を指すカーソルを返します。</summary>
    /// <returns>元と等価なカーソル。</returns>
    public Cursol Copy() => this with { };

    /// <summary>この空白処理で進めた範囲を、開始時の継承空白の量へ加えます。</summary>
    internal Cursol CountInheritedWhiteSpaceFrom(Cursol start)
        => this with { InheritedWhiteSpaceLength = start.InheritedWhiteSpaceLength + Index - start.Index };

    /// <summary>明示した空白の境界から戻るとき、呼び出し元で数えていた継承空白の量を引き継ぎます。</summary>
    internal Cursol RestoreInheritedWhiteSpaceFrom(Cursol start)
        => this with { InheritedWhiteSpaceLength = start.InheritedWhiteSpaceLength };

    /// <summary>継承空白による移動を除き、要素が入力を消費したか判定します。</summary>
    internal bool HasInputProgressFrom(Cursol start)
        => Index != start.Index
            && (!ReferenceEquals(document, start.document)
                || Index - start.Index != InheritedWhiteSpaceLength - start.InheritedWhiteSpaceLength);

    /// <summary>同じ文書の同じ位置を指すカーソルが等しいことを確認します。</summary>
    public bool Equals(Cursol other) => ReferenceEquals(document, other.document) && Index == other.Index;

    /// <summary>カーソルの文書と位置に対応するハッシュコードを返します。</summary>
    public override int GetHashCode() => HashCode.Combine(document, Index);

    /// <summary>入力全体のUTF-16コード単位数。全文の文字列を作らずに取得する。</summary>
    public int Length => document?.Length ?? 0;

    internal ReadOnlySpan<char> StringSource => document is null ? default : document.StringSource;
    internal ReadOnlySpan<byte> AsciiPrefix => document is null ? default : document.AsciiPrefix;

    Cursol(Document document) => this.document = document;

    /// <summary>現在位置からストリームの末尾までのUTF-8バイトを所有する。ストリームの所有権は呼び出し元が保持する。</summary>
    public static Cursol FromUtf8(Stream source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.CanSeek)
        {
            var data = new byte[checked((int)Math.Max(0, source.Length - source.Position))];
            source.ReadExactly(data);
            return new Cursol(new Document(data, data.Length));
        }

        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        return new Cursol(new Document(buffer.GetBuffer(), checked((int)buffer.Length)));
    }

    /// <summary>文字列またはストリームから一度だけ読み込んだバイト列を共有する。</summary>
    sealed class Document
    {
        readonly string? text;
        readonly byte[]? bytes;
        readonly int byteCount;
        readonly int prefix;
        readonly int trailingAscii;
        char[]? decoded;
        readonly Utf8Blocks? blocks;

        /// <summary>連続した文字参照で、区画表と読み取りスレッドごとの領域を引き直さずに使う直近の区画。</summary>
        Utf8Blocks.Window? recent;

        public Document(string text)
        {
            this.text = text;
            Length = text.Length;
        }

        public Document(byte[] bytes, int count)
        {
            this.bytes = bytes;
            byteCount = count;
            ReadOnlySpan<byte> data = bytes.AsSpan(0, byteCount);
            var first = data.IndexOfAnyInRange((byte)128, byte.MaxValue);
            prefix = first < 0 ? byteCount : first;
            Length = prefix;
            if (first < 0)
            {
                return;
            }

            // 末尾のASCIIは文書全体のバイト数とUTF-16長の差だけで位置を求められる。
            int end = data.LastIndexOfAnyInRange((byte)128, byte.MaxValue) + 1;
            blocks = new Utf8Blocks(bytes, prefix, end);
            trailingAscii = blocks.Length;
            Length = trailingAscii + (count - end);
        }

        public int Length { get; }
        // 明示的に全文を取得するときだけ文字の配列を生成し、以降の取得では同じ配列を使う。
        public ReadOnlySpan<char> Text
        {
            get
            {
                if (text is not null)
                {
                    return text;
                }

                if (Volatile.Read(ref decoded) is { } existing)
                {
                    return existing;
                }

                var chars = Encoding.UTF8.GetChars(bytes!, 0, byteCount);
                return Interlocked.CompareExchange(ref decoded, chars, null) ?? chars;
            }
        }
        public ReadOnlySpan<char> StringSource => text;
        public ReadOnlySpan<byte> AsciiPrefix => bytes.AsSpan(0, prefix);

        public char this[int index]
        {
            get
            {
                if (text is { } s)
                {
                    return (uint)index < (uint)s.Length ? s[index] : NullCharacter;
                }

                if ((uint)index < (uint)prefix)
                {
                    ReadOnlySpan<byte> source = bytes;
                    return (char)source[index];
                }

                return ReadSuffix(index);
            }
        }

        /// <summary>先頭のASCII範囲を除いた位置から1文字を読む。</summary>
        /// <param name="index">UTF-16位置。</param>
        /// <returns>文書内なら対象文字、文書外ならヌル文字。</returns>
        char ReadSuffix(int index)
        {
            if ((uint)index >= (uint)trailingAscii)
            {
                return (uint)index < (uint)Length ? (char)bytes![index + (byteCount - Length)] : NullCharacter;
            }

            var window = Volatile.Read(ref recent);
            if (window is null || window.ThreadId != Environment.CurrentManagedThreadId || !window.Contains(index))
            {
                window = blocks!.GetWindow(index);
                Volatile.Write(ref recent, window);
            }

            int relative = index - window.Start.Unit;
            return window.IsAscii ? (char)bytes![window.Start.Byte + relative] : window.Characters![relative];
        }

        public int GoFoward(int index, int step)
            => step > 0 ? (int)Math.Min((long)index + step, Length) : Math.Min(index + step, Length);
    }

    /// <summary>バイト区画の境界だけを記録し、カーソルから要求された区画の文字を読む。</summary>
    sealed class Utf8Blocks
    {
        /// <summary>各区画の目標バイト数。UTF-8の継続バイトが続く場合は最大3バイトだけ延長する。</summary>
        const int BlockBytes = 4096;

        /// <summary>バイト位置とUTF-16位置が対応する区画境界。</summary>
        /// <param name="Byte">先頭からのバイト数。</param>
        /// <param name="Unit">先頭からのUTF-16コード単位数。</param>
        internal readonly record struct Boundary(int Byte, int Unit);

        /// <summary>直近の区画のUTF-16位置と、その区画に必要な文字を保つ。</summary>
        internal sealed class Window
        {
            /// <summary>この作業領域の読み取り・更新を行うスレッドの識別子。</summary>
            internal readonly int ThreadId = Environment.CurrentManagedThreadId;

            /// <summary>区画先頭のバイト位置とUTF-16位置。</summary>
            internal Boundary Start;

            /// <summary>区画のUTF-16コード単位数。まだ未使用なら0。</summary>
            internal int Length;

            /// <summary>元のバイト列で直接参照できる区画かどうか。</summary>
            internal bool IsAscii;

            /// <summary>非ASCIIを含む区画を読み出すときだけ必要な作業領域。</summary>
            internal char[]? Characters;

            /// <summary>指定された文書内の位置をこの区画から参照できるか調べる。</summary>
            /// <param name="index">文書先頭からのUTF-16位置。</param>
            /// <returns>現在保持する範囲にある場合はtrue。</returns>
            internal bool Contains(int index) => (uint)(index - Start.Unit) < (uint)Length;
        }

        /// <summary>一つの読み取りスレッドだけが使う、境界をまたぐ後戻り用の2区画。</summary>
        sealed class Reader
        {
            /// <summary>最後に読み取った区画。</summary>
            internal Window Current = new();

            /// <summary>直前の異なる区画、または次の読み込みに使う領域。</summary>
            internal Window Previous = new();
        }

        /// <summary>文書が所有するバイト列。</summary>
        readonly byte[] bytes;

        /// <summary>非ASCII開始位置から入力末尾までの区画境界。</summary>
        readonly List<Boundary> boundaries;

        /// <summary>並行して同じ文書を読んでも復号中の領域を共有しない。</summary>
        readonly ConditionalWeakTable<Thread, Reader> readers = new();

        /// <summary>全文のUTF-16コード単位数。</summary>
        internal int Length => boundaries[^1].Unit;

        /// <summary>文字を展開せず、UTF-8の区画ごとの文字数から位置対応を作る。</summary>
        /// <param name="bytes">読み取り元。</param>
        /// <param name="prefix">先頭に連続するASCIIの長さ。</param>
        /// <param name="count">読み取り元の有効バイト数。prefix より大きい。</param>
        internal Utf8Blocks(byte[] bytes, int prefix, int count)
        {
            this.bytes = bytes;
            boundaries = new((count - prefix - 1) / BlockBytes + 2);
            int unit = prefix;
            int offset = prefix;
            while (offset < count)
            {
                boundaries.Add(new Boundary(offset, unit));
                var remaining = bytes.AsSpan(offset, count - offset);
                int size = BlockLength(remaining);
                unit += Encoding.UTF8.GetCharCount(remaining[..size]);
                offset += size;
            }

            boundaries.Add(new Boundary(count, unit));
        }

        /// <summary>区画をまたぐ可能性のあるUTF-8列の途中では分割しない。</summary>
        /// <param name="remaining">現在の区画から始まる残りの入力。</param>
        /// <returns>区画の長さ。孤立した継続バイトが続いても上限を超えない。</returns>
        static int BlockLength(ReadOnlySpan<byte> remaining)
        {
            int size = Math.Min(BlockBytes, remaining.Length);
            // 正しいUTF-8でも、既定の置換処理がまとめて消費する不完全な列でも、継続バイトは最大3個。
            while (size < remaining.Length && size < BlockBytes + 3 && (remaining[size] & 0xc0) == 0x80)
            {
                size++;
            }

            return size;
        }

        /// <summary>現在のスレッドで指定位置を参照できる区画を用意する。</summary>
        /// <param name="index">非ASCII開始位置から末尾の連続ASCIIの直前までのUTF-16位置。</param>
        /// <returns>現在のスレッドだけが読み書きする区画。</returns>
        internal Window GetWindow(int index)
        {
            var reader = readers.GetValue(Thread.CurrentThread, static _ => new Reader());
            if (reader.Current.Contains(index))
            {
                return reader.Current;
            }

            var next = reader.Previous;
            if (!next.Contains(index))
            {
                LoadWindow(next, index);
            }

            reader.Previous = reader.Current;
            reader.Current = next;
            return next;
        }

        /// <summary>指定位置が含まれる区画を選び、必要な場合にその区画だけを復号する。</summary>
        /// <param name="window">書き換える作業領域。</param>
        /// <param name="index">文書内のUTF-16位置。</param>
        void LoadWindow(Window window, int index)
        {
            int lower = 0;
            int upper = boundaries.Count - 1;
            while (upper - lower > 1)
            {
                int middle = lower + (upper - lower) / 2;
                if (index < boundaries[middle].Unit)
                {
                    upper = middle;
                }
                else
                {
                    lower = middle;
                }
            }

            var start = boundaries[lower];
            var end = boundaries[upper];
            ReadOnlySpan<byte> data = bytes.AsSpan(start.Byte, end.Byte - start.Byte);
            window.IsAscii = Ascii.IsValid(data);
            if (!window.IsAscii)
            {
                window.Characters ??= new char[Math.Min(BlockBytes + 3, Length - boundaries[0].Unit)];
                Encoding.UTF8.GetChars(data, window.Characters);
            }

            window.Start = start;
            window.Length = end.Unit - start.Unit;
        }
    }
}
