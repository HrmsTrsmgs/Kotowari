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
        var tested = ArrangeFor子のnull成功値を返します(childValue: null);

        var result = tested.Parse(new Cursol("a!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeNull();
        result.Cursol.Index.Should().Be(1);
    }

    /// <summary>一文字を消費して指定値を返す子をデバッグパーサーで包みます。</summary>
    /// <param name="childValue">子が成功時に返す解析値。</param>
    static DebugParser<string?> ArrangeFor子のnull成功値を返します(string? childValue)
    {
        var tested =
            new DebugParser<string?>(
                ParserConverter.Create<string?, char>(new CharParser('a'), _ => childValue),
                () => { });
        return tested;
    }

    /// <summary>子が文字を読めたとき、デバッグ処理を挟んでも成功値とカーソルは子の結果に一致する。</summary>
    [Fact]
    public void 内部パーサーと同じように成功します()
    {
        var cursol = new Cursol("public");
        var (tested, child) = ArrangeFor内部パーサーと同じように成功します();
        var result = tested.Parse(cursol);
        var expected = child.Parse(cursol);
        result.IsSuccess.Should().Be(expected.IsSuccess);
        result.Cursol.Should().Be(expected.Cursol);
        result.Parsed.Should().Be(expected.Parsed);
    }

    /// <summary>同じ子を単体でもデバッグパーサー経由でも呼べるようにします。</summary>
    static (DebugParser<char> Tested, CharParser Child) ArrangeFor内部パーサーと同じように成功します()
    {
        var child = new CharParser('p');
        return (new(child, () => { }), child);
    }

    /// <summary>子が消費して失敗した位置を引き継ぎ、解析値は取得できません。</summary>
    [Fact]
    public void 子が消費した位置で失敗します()
    {
        var document = new Cursol("_pub!");
        var tested = ArrangeFor子が消費した位置で失敗します();

        var result = tested.Parse(document.GoFoward(1));

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(document.GoFoward(3));
        var readParsed = () => result.Parsed;
        readParsed.Should().Throw<InvalidOperationException>();
    }

    /// <summary>消費して失敗する子を、処理のないデバッグパーサーで包みます。</summary>
    static DebugParser<char> ArrangeFor子が消費した位置で失敗します()
        => new(new ConsumingFailureCharParser(), () => { });

    /// <summary>子が失敗する解析でも、コールバックを子の直前に一度だけ実行します。</summary>
    [Fact]
    public void コールバックは解析時に子より先に一度だけ実行します()
    {
        var (tested, calls) = ArrangeForコールバックは解析時に子より先に一度だけ実行します();

        calls.Should().BeEmpty();

        tested.Parse(new Cursol("public"));

        calls.Should().Equal("コールバック", "子");
    }

    /// <summary>解析に失敗する子とコールバックを呼び出し順に記録します。</summary>
    static (DebugParser<char> Tested, List<string> Calls) ArrangeForコールバックは解析時に子より先に一度だけ実行します()
    {
        var calls = new List<string>();
        var child =
            new CallbackCharParser((current, _) =>
            {
                calls.Add("子");
                return (false, current, 0);
            });
        var tested = new DebugParser<char>(child, () => calls.Add("コールバック"));
        return (tested, calls);
    }
}
