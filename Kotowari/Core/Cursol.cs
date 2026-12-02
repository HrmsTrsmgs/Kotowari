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

    /// <summary>
    /// 入力文字列の読み取り・位置計算と、Cursol間で共有する文書の同一性を担う。
    /// </summary>
    sealed class Document(string text)
    {
        /// <summary>読み取り位置に関係なく保持する、文書全体の UTF-16 文字列。</summary>
        readonly string input = text;

        /// <summary>どの位置のカーソルからも同じ文書を参照できます。</summary>
        public ReadOnlySpan<char> Text => input;

        /// <summary>生成時に長さを取得し、null 入力の既存の例外発生時点を保ちます。</summary>
        public int Length { get; } = text.Length;

        /// <summary>負の位置と終端以降を、例外を経由せず同じヌル文字として扱います。</summary>
        /// <remarks>読み取り時の例外処理を避ける判断と測定は 2026-10-18-string-tuning.md を参照してください。</remarks>
        public char this[int index]
            => (uint)index < (uint)input.Length
                ? input[index]
                : NullCharacter;

        /// <summary>現在位置からの移動量を適用し、文書の終端を越えない位置を返します。</summary>
        public int GoFoward(int index, int step)
        {
            if (step > 0)
            {
                // 正方向は加算時のオーバーフローを避けてから文書末尾に収める。
                return (int)Math.Min((long)index + step, Length);
            }

            return Math.Min(index + step, Length);
        }
    }
}
