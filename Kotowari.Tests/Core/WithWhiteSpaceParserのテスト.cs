using AwesomeAssertions;
using Marimo.Kotowari.Core;

using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>前置空白を読み飛ばした後の子の結果と、空白規則が進まない場合の扱いを検証する。</summary>
public class WithWhiteSpaceParserのテスト
{
    /// <summary>先頭の下線を読み飛ばした後、子が一文字を消費して返した null を成功値として保持する。</summary>
    [Fact]
    public void 子のnull成功値を保持します()
    {
        var tested = ArrangeFor子のnull成功値を保持します(childValue: null);

        var result = tested.Parse(new Cursol("__a!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeNull();
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>下線を先に読み飛ばし、その後で指定の値を返す子を実行します。</summary>
    /// <param name="childValue">子の成功時の値。</param>
    static WithWhiteSpaceParser<string?> ArrangeFor子のnull成功値を保持します(string? childValue)
        => new(
            new CharParser('_'),
            ParserConverter.Create<string?, char>(new CharParser('a'), _ => childValue));

    /// <summary>先頭空白の規則が位置を進めず成功すると、繰り返す前に InvalidOperationException を投げる。</summary>
    [Fact]
    public void 空白が入力を消費せず成功したら例外を投げます()
    {
        var tested = ArrangeFor空白が入力を消費せず成功したら例外を投げます();
        var parse = () => tested.Parse(new Cursol("a"));

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>先頭で無消費成功する空白規則と、その後ろで文字を読む子を用意します。</summary>
    static WithWhiteSpaceParser<char> ArrangeFor空白が入力を消費せず成功したら例外を投げます()
        => new(
            CallbackCharParser.SucceedWithoutConsumingOnce(' '),
            new CharParser('a'));

}
