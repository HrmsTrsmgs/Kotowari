using AwesomeAssertions;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>一度に一語ずつ不一致にしたシーケンスの入力を作れることを検証します。</summary>
public class SequenceTestDataのテスト
{
    /// <summary>各入力は途中の一語だけを変えるか、最後の一語だけを短縮します。</summary>
    [Fact]
    public void 一度に一語だけ不一致にして最後の語は末尾を短縮します()
    {
        var inputs = SequenceTestData.FailedInputs("ab cd ef gh");

        inputs.Select(it => it.Data).Should().Equal("ax cd ef gh", "ab cx ef gh", "ab cd ex gh", "ab cd ef g");
    }

    /// <summary>途中の語が x で終わっていても、実際に異なる語を作ります。</summary>
    [Fact]
    public void 末尾がxの語も元の語とは異なる値に変わります()
    {
        var inputs = SequenceTestData.FailedInputs("ax b");

        inputs.Select(it => it.Data).Should().Equal("ay b", "ax ");
    }
}
