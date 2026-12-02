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
        var tested =
            new DebugParser<string?>(
                ParserConverter.Create<string?, char>(new CharParser('a'), _ => null),
                () => { });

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
        result.Cursol.Should().Be(expected.Cursol);
        result.Parsed.Should().Be(expected.Parsed);
    }
    /// <summary>子が消費して失敗した位置を引き継ぎ、解析値は取得できません。</summary>
    [Fact]
    public void 子が消費した位置で失敗します()
    {
        var document = new Cursol("_pub!");
        var tested = new DebugParser<char>(new ConsumingFailureCharParser(), () => { });

        var result = tested.Parse(document.GoFoward(1));

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(document.GoFoward(3));
        var readParsed = () => result.Parsed;
        readParsed.Should().Throw<InvalidOperationException>();
    }

    /// <summary>子が失敗する解析でも、コールバックを子の直前に一度だけ実行します。</summary>
    [Fact]
    public void コールバックは解析時に子より先に一度だけ実行します()
    {
        var calls = new List<string>();
        var child =
            new CallbackCharParser((current, _) =>
            {
                calls.Add("子");
                return (false, current, 0);
            });
        var tested = new DebugParser<char>(child, () => calls.Add("コールバック"));

        calls.Should().BeEmpty();

        tested.Parse(new Cursol("public"));

        calls.Should().Equal("コールバック", "子");
    }
}
