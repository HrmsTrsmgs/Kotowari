using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Core;

/// <summary>前後の空白を読み飛ばさずに指定した単語を照合し、入力側の表記を返します。途中で不一致になれば開始位置で失敗します。</summary>
/// <param name="word">照合する単語。空の文字列は入力を消費せず成功します。</param>
/// <param name="ignoreCase">解析時のカルチャーで大文字と小文字を区別せずに照合する場合は true。</param>
public class WordParser(string word, bool ignoreCase = false) : Parser<string>
{
    /// <summary>単語を構成する文字ごとの照合規則。解析時のカルチャーで比較し、元の表記は入力から取得します。</summary>
    Parser<char>[] Parsers { get; } = [.. word.Select(c => new CharParser(c, ignoreCase))];

    /// <summary>文字の照合で大文字と小文字を区別しないかどうか。</summary>
    public bool IgnoreCase { get; } = ignoreCase;

    /// <summary>前後の空白を読み飛ばさず、大文字と小文字を区別して照合します。</summary>
    /// <param name="word">照合する単語。</param>
    /// <param name="whiteSpace">null は指定できません。この引数で前後の空白を消費することはありません。</param>
    /// <exception cref="ArgumentNullException"><paramref name="whiteSpace"/> が null の場合。</exception>
    public WordParser(string word, Parser<char> whiteSpace)
        : this(word, false, whiteSpace)
    {
    }

    /// <summary>空白パーサーの指定とは独立に、単語と大小文字の指定で照合します。</summary>
    /// <param name="word">照合する単語。</param>
    /// <param name="ignoreCase">解析時のカルチャーで大文字と小文字を区別せずに照合する場合は true。</param>
    /// <param name="whiteSpace">null は指定できません。後置空白を消費するには WithWhiteSpace を使用します。</param>
    /// <exception cref="ArgumentNullException"><paramref name="whiteSpace"/> が null の場合。</exception>
    public WordParser(string word, bool ignoreCase, Parser<char> whiteSpace)
        : this(word, ignoreCase)
    {
        ArgumentNullException.ThrowIfNull(whiteSpace);
    }

    /// <summary>単語がすべて一致したときだけ、入力側の表記を文字列にします。</summary>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out string parsed)
    {
        if (!TryMatch(start, out next))
        {
            parsed = default;
            return false;
        }

        parsed = MatchedText(start);
        return true;
    }

    /// <inheritdoc/>
    internal override bool TryParseWithoutValueCore(Cursol start, out Cursol next)
        => GetType() == typeof(WordParser)
            ? TryMatch(start, out next)
            : base.TryParseWithoutValueCore(start, out next);

    /// <summary>文字列をまだ生成せず、すべての文字の一致を確かめます。</summary>
    /// <param name="start">単語の先頭。</param>
    /// <param name="next">成功時は単語の直後、失敗時は先頭。</param>
    /// <returns>単語全体が一致した場合は true。</returns>
    bool TryMatch(Cursol start, out Cursol next)
    {
        var current = start;
        foreach (var parser in Parsers)
        {
            if (!parser.TryParseCore(current, out var childNext, out _))
            {
                next = start;
                return false;
            }

            current = childNext;
        }

        next = current;
        return true;
    }

    /// <summary>一致した入力を中間配列なしで文字列にし、範囲外のヌル文字も残します。</summary>
    /// <param name="start">照合に成功した単語の先頭。</param>
    /// <returns>定義語の長さに対応する、大小文字を含めた入力側の表記。</returns>
    string MatchedText(Cursol start)
    {
        var text = start.Text;
        if ((uint)start.Index <= (uint)text.Length && Parsers.Length <= text.Length - start.Index)
        {
            return new string(text.Slice(start.Index, Parsers.Length));
        }

        // 先頭より前や終端のヌル文字は、文書の範囲を切り出すだけでは復元できない。
        return string.Create(Parsers.Length, start, static (characters, current) =>
        {
            foreach (ref var character in characters)
            {
                character = current.Current;
                current = current.GoFoward(1);
            }
        });
    }
}
