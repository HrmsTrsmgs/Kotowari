using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>単語列の各位置を個別に不一致にする、シーケンス用の失敗入力を組み立てる。</summary>
static class SequenceTestData
{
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
            words[i] = original[..^1] + (i == words.Length - 1 ? "" : "x");
            cases.Add(string.Join(' ', words));
            words[i] = original;
        }
        return cases;
    }
}
