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
        var tested = new WithWhiteSpaceParser<string?>(
            new CharParser('_'),
            ParserConverter.Create<string?, char>(new CharParser('a'), _ => null));

        var result = tested.Parse(new Cursol("__a!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeNull();
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>先頭空白の規則が位置を進めず成功すると、繰り返す前に InvalidOperationException を投げる。</summary>
    [Fact]
    public void 空白が入力を消費せず成功したら例外を投げます()
    {
        var attempts = 0;
        var tested = new WithWhiteSpaceParser<char>(
            new CallbackCharParser((_, _) =>
                ++attempts == 1
                    ? (true, ' ', 0)
                    : throw new NotSupportedException("反復が停止しませんでした")),
            new CharParser('a'));
        var parse = () => tested.Parse(new Cursol("a"));

        parse.Should().Throw<InvalidOperationException>();
    }

}
