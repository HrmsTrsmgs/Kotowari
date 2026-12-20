namespace Marimo.Kotowari.Core;

/// <summary>条件を満たす現在位置の文字を返し、満たさない場合は開始位置で失敗します。</summary>
/// <param name="condition">現在位置の文字を受理するかを判定する関数。範囲外でもヌル文字を渡すため、終端で失敗させるにはこの文字を拒否する必要があります。</param>
public class ConditionalCharParser(Func<char, bool> condition) : Parser<char>
{
    /// <summary>入力内の連続する一致を走査し、カーソルをまとめて進めます。</summary>
    /// <param name="start">走査の開始位置。</param>
    /// <param name="next">最初の不一致文字、入力終端、または範囲外の開始位置。</param>
    /// <returns>入力内の文字との不一致で走査を終えた場合は true。範囲外では既存の規則に戻り、番兵文字を一度だけ判定します。</returns>
    internal bool TrySkipMatchingCharacters(Cursol start, out Cursol next)
    {
        var text = start.StringSource;
        var index = start.Index;
        if (!text.IsEmpty)
        {
            while ((uint)index < (uint)text.Length && condition(text[index]))
            {
                index++;
            }
        }
        else
        {
            var bytes = start.AsciiPrefix;
            while ((uint)index < (uint)bytes.Length && condition((char)bytes[index]))
            {
                index++;
            }
            if (index >= bytes.Length && index < start.Length)
            {
                var cursor = start.GoFoward(index - start.Index);
                while (cursor.Index < cursor.Length && condition(cursor.Current))
                {
                    cursor = cursor.GoFoward(1);
                }

                next = cursor;
                return cursor.Index < cursor.Length;
            }
        }

        next = index == start.Index ? start : start.GoFoward(index - start.Index);
        return (uint)index < (uint)start.Length;
    }

    /// <inheritdoc/>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, out char parsed)
    {
        var c = start.Current;
        if (condition(c))
        {
            next = start.GoFoward(1);
            parsed = c;
            return true;
        }

        next = start;
        parsed = default;
        return false;
    }
}
