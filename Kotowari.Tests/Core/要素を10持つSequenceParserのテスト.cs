using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>10要素を順に照合するシーケンスの成功値と、単語が一致しない場合の失敗を検証する。</summary>
public class 要素を10持つSequenceParserのテスト
{
    /// <summary>全10語が定義順に一致する半角スペース区切りの入力。</summary>
    const string SuccessInput = "ab cd ef gh ij kl mn op qr st";

    /// <summary>半角スペースを親の後置空白規則に指定した10語のシーケンスを保持します。</summary>
    readonly Parser<(string, string, string, string, string, string, string, string, string, string)> tested =
        new SequenceParser<string, string, string, string, string, string, string, string, string, string>(
            new WordParser("ab"),
            new WordParser("cd"),
            new WordParser("ef"),
            new WordParser("gh"),
            new WordParser("ij"),
            new WordParser("kl"),
            new WordParser("mn"),
            new WordParser("op"),
            new WordParser("qr"),
            new WordParser("st"))
            .WithWhiteSpace(new CharParser(' '));

    /// <summary>親に空白を指定した10要素の列は、各単語を定義順のタプルとして返し、入力全体を消費する。</summary>
    [Fact]
    public void 親に指定した空白規則で十個の単語を読み込み末尾まで進みます()
    {
        var result = tested.Parse(new Cursol(SuccessInput));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(("ab", "cd", "ef", "gh", "ij", "kl", "mn", "op", "qr", "st"));
        result.Cursol.Index.Should().Be(SuccessInput.Length);
    }

    /// <summary>一致する入力を基に、各単語を一箇所ずつ不一致にしたケースを提供する。</summary>
    public static TheoryData<string> FailedInputs => SequenceTestData.FailedInputs(SuccessInput);

    /// <summary>10語のうちどの一語を不一致にしても、残りの単語が正しいだけではシーケンスは成功しない。</summary>
    /// <param name="入力">一箇所の単語が一致しない入力列。</param>
    [Theory]
    [MemberData(nameof(FailedInputs))]
    public void 親に空白規則を指定してもいずれかの単語が一致しなければ失敗します(string 入力)
    {
        tested.Parse(new Cursol(入力)).IsSuccess.Should().BeFalse();
    }
}
