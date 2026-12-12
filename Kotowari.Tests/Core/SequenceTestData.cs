using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>シーケンスの各子が失敗する場合に使う入力と、呼び出しを記録する子を用意します。</summary>
static class SequenceTestData
{
    /// <summary>呼び出し順と位置を記録し、指定の子だけが入力を消費して失敗する子を用意します。</summary>
    /// <param name="failingChild">一から数えた、失敗を返す子の順番。</param>
    /// <param name="calls">呼び出された子の順番と開始位置を追加する記録先。</param>
    /// <param name="step">子一つが成功時にも失敗時にも消費する文字数。</param>
    internal static Func<int, CallbackCharParser> FailingChildren(
        int failingChild,
        List<(int Order, int Position)> calls,
        int step)
        => order => new((current, index) =>
        {
            calls.Add((order, index));
            return (order != failingChild, current, step);
        });

    /// <summary>呼び出し順を記録し、指定の子だけが例外を投げる子を用意します。</summary>
    /// <param name="throwingChild">一から数えた、例外を投げる子の順番。</param>
    /// <param name="exception">指定の子が投げる例外のインスタンス。</param>
    /// <param name="calls">呼び出された子の順番を追加する記録先。</param>
    /// <param name="step">子一つが成功時に消費する文字数。</param>
    internal static Func<int, CallbackCharParser> ThrowingChildren(
        int throwingChild,
        Exception exception,
        List<int> calls,
        int step)
        => order => new((current, _) =>
        {
            calls.Add(order);
            if (order == throwingChild)
            {
                throw exception;
            }

            return (true, current, step);
        });

    /// <summary>一致する単語列から、一度に一語だけ不一致にした失敗入力を作る。</summary>
    /// <param name="successInput">空でない単語を半角スペースで区切った成功入力。</param>
    /// <returns>各単語の末尾を変更した入力。最後の単語は途中で終わる入力とする。</returns>
    internal static TheoryData<string> FailedInputs(string successInput)
    {
        var words = successInput.Split(' ');
        var cases = new TheoryData<string>();
        for (var i = 0; i < words.Length; i++)
        {
            var original = words[i];
            var alternative = original.Last() == 'x' ? "y" : "x";
            words[i] = original[..^1] + (i == words.Length - 1 ? "" : alternative);
            cases.Add(string.Join(' ', words));
            words[i] = original;
        }
        return cases;
    }
}
