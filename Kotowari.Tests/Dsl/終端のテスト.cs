using AwesomeAssertions;
using Xunit;
using static Marimo.Kotowari.Dsl.Grammar;

namespace Marimo.Kotowari.Tests.Dsl;

public sealed class 終端のテスト
{
    [Fact(Skip = "[公開DSL 025] 一文字の字句を実装する際に解除する。")]
    public void 一文字の字句は指定した文字に一致します()
    {
        Char('x').ParseAll("x").Value.Should().Be('x');
    }

    [Fact(Skip = "[公開DSL 026] 一文字の字句を実装する際に解除する。")]
    public void 一文字の字句は別の文字では解析に失敗します()
    {
        Char('x').ParseAll("y").IsSuccess.Should().BeFalse();
    }

    [Theory(Skip = "[公開DSL 027] 文字候補の名前と契約を確認し、字句を実装する際に解除する。")]
    [InlineData('+')]
    [InlineData('-')]
    public void 複数の候補から一文字を選びます(char choice)
    {
        Chars("+-").ParseAll(choice.ToString()).Value.Should().Be(choice);
    }

    [Fact(Skip = "[公開DSL 028] 文字候補の名前と契約を確認し、字句を実装する際に解除する。")]
    public void 候補に含まれない文字では解析に失敗します()
    {
        Chars("+-").ParseAll("*").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 029] 文字列リテラルを実装する際に解除する。")]
    public void 文字列リテラルは指定した文字列全体を返します()
    {
        Text("let").ParseAll("let").Value.Should().Be("let");
    }

    [Fact(Skip = "[公開DSL 030] 文字列リテラルを実装する際に解除する。")]
    public void 文字列リテラルは途中までしか一致しないと解析に失敗します()
    {
        Text("let").ParseAll("le").IsSuccess.Should().BeFalse();
    }

    [Fact(Skip = "[公開DSL 031] 述語付き字句を実装する際に解除する。")]
    public void 述語を満たした一文字を返します()
    {
        Char(char.IsAsciiDigit).ParseAll("7").Value.Should().Be('7');
    }

    [Fact(Skip = "[公開DSL 032] 述語付き字句を実装する際に解除する。")]
    public void 述語を満たさない文字では解析に失敗します()
    {
        Char(char.IsAsciiDigit).ParseAll("x").IsSuccess.Should().BeFalse();
    }
}
