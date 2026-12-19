using Marimo.Kotowari.Core;

namespace Marimo.Kotowari;

/// <summary>前置・後置に共通する空白の反復処理です。</summary>
internal static class WhiteSpaceSkipper
{
    /// <summary>親の規則で進めた空白を、反復要素の進捗から除けるようカーソルに数えます。</summary>
    public static Cursol SkipInherited<T>(Parser<T> whiteSpace, Cursol cursol)
        => Skip(whiteSpace, cursol).CountInheritedWhiteSpaceFrom(cursol);

    /// <summary>空白が入力を消費して失敗した場合も、その失敗で進んだ位置は返しません。</summary>
    /// <param name="whiteSpace">成功のたびに入力位置を変える規則。成功値は使用しません。</param>
    /// <param name="cursol">空白を探し始める位置。</param>
    /// <returns>空白がなければ開始位置、それ以外は最後に空白が成功した位置。</returns>
    /// <exception cref="InvalidOperationException">空白規則が開始時と同じ位置で成功した場合。</exception>
    public static Cursol Skip<T>(Parser<T> whiteSpace, Cursol cursol)
        => whiteSpace.TryParseWithoutValue(cursol, out var next)
            ? SkipAfterFirst(whiteSpace, cursol, next)
            : cursol;

    /// <summary>最初の成功位置を確認し、残りの空白を読み飛ばします。</summary>
    static Cursol SkipAfterFirst<T>(Parser<T> whiteSpace, Cursol start, Cursol current)
    {
        EnsureProgress(start, current);

        if ((Parser)whiteSpace is ConditionalCharParser conditional
            && conditional.GetType() == typeof(ConditionalCharParser)
            && conditional.TrySkipMatchingCharacters(current, out current))
        {
            return current;
        }

        while (whiteSpace.TryParseWithoutValue(current, out var next))
        {
            EnsureProgress(current, next);
            current = next;
        }

        return current;
    }

    /// <summary>空白規則の無消費成功による無限反復を防ぎます。</summary>
    static void EnsureProgress(Cursol start, Cursol next)
    {
        if (next.Index == start.Index)
        {
            throw new InvalidOperationException("空白パーサーが入力を消費せず成功しました。");
        }
    }
}
