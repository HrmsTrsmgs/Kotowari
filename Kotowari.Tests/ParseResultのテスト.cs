using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests;

/// <summary>解析結果が保持する成否・値・カーソルと、失敗時の値取得の制約を検証する。</summary>
public class ParseResultのテスト
{
    /// <summary>成功結果からは、渡した解析値と同じ文書・位置のカーソルを取得できる。</summary>
    [Fact]
    public void 成功結果は値とカーソルを保持します()
    {
        var cursol = new Cursol("text");

        var result = ParseResult<string>.Success(cursol, "parsed");
        string parsed = result.Parsed;

        result.IsSuccess.Should().BeTrue();
        (result.Cursol == cursol).Should().BeTrue();
        parsed.Should().Be("parsed");
    }

    /// <summary>失敗結果は成功フラグを立てず、指定されたカーソルを保持する。</summary>
    [Fact]
    public void 失敗結果はカーソルを保持します()
    {
        var cursol = new Cursol("text");

        var result = ParseResult<string>.Failure(cursol);

        result.IsSuccess.Should().BeFalse();
        (result.Cursol == cursol).Should().BeTrue();
    }

    /// <summary>失敗結果の Parsed を読むと InvalidOperationException になる。</summary>
    [Fact]
    public void 失敗結果から値は取得できません()
    {
        var action = () => ParseResult<string>.Failure(new Cursol("text")).Parsed;

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>null を値に持つ成功結果でも、成功フラグとカーソルが失われない。</summary>
    [Fact]
    public void 成功結果はnullを値として保持します()
    {
        var cursol = new Cursol("text");
        var result = ParseResult<string?>.Success(cursol, null);

        result.IsSuccess.Should().BeTrue();
        (result.Cursol == cursol).Should().BeTrue();
        result.Parsed.Should().BeNull();
    }
}
