using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>デバッグ用アクションの呼び出しと、子の解析結果を変えないことを検証する。</summary>
public class DebugParserのテスト
{
    /// <summary>子の解析値が null でも成功と一文字の消費を維持する。</summary>
    [Fact]
    public void 子のnull成功値を返します()
    {
        var tested = new DebugParser<string?>(
            ParserConverter.Create<string?, char>(new CharParser('a'), _ => null), () => { });

        var result = tested.Parse(new Cursol("a!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeNull();
        result.Cursol.Index.Should().Be(1);
    }

    /// <summary>子が文字を読めたとき、デバッグ処理を挟んでも成功値とカーソルは子の結果に一致する。</summary>
    [Fact]
    public void 内部パーサーと同じように成功します()
    {
        var cursol = new Cursol("public");
        var parser = new CharParser('p');
        var tested = new DebugParser<char>(parser, () => { });
        var result = tested.Parse(cursol);
        var expected = parser.Parse(cursol);
        result.IsSuccess.Should().Be(expected.IsSuccess);
        (result.Cursol == expected.Cursol).Should().BeTrue();
        result.Parsed.Should().Be(expected.Parsed);
    }
    /// <summary>子が失敗すると、同じ位置で失敗し、子と同様に解析値を取り出せない。</summary>
    [Fact]
    public void 内部パーサーと同じように失敗します()
    {
        var cursol = new Cursol("public");
        var parser = new CharParser('a');
        var tested = new DebugParser<char>(parser, () => { });
        var result = tested.Parse(cursol);
        var expected = parser.Parse(cursol);
        result.IsSuccess.Should().Be(expected.IsSuccess);
        (result.Cursol == expected.Cursol).Should().BeTrue();
        var readParsed = () => tested.Parse(new Cursol("public")).Parsed;
        var readExpected = () => parser.Parse(new Cursol("public")).Parsed;
        readParsed.Should().Throw<InvalidOperationException>();
        readExpected.Should().Throw<InvalidOperationException>();
    }

    /// <summary>文字が一致しない解析でも指定アクションを呼び、生成時には呼ばない。</summary>
    [Fact]
    public void 指定したアクションを呼びます()
    {
        bool isActioned = false;
        var cursol = new Cursol("public");
        var parser = new CharParser('a');
        var tested = new DebugParser<char>(parser, () => isActioned = true);

        isActioned.Should().BeFalse();
        tested.Parse(cursol);
        isActioned.Should().BeTrue();
    }
}
