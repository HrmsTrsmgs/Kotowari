using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>遅延取得した再帰先の評価時期と、そのパーサーが返す値・成否・位置を検証する。</summary>
public class RecursiveParserのテスト
{
    /// <summary>再帰先の null は成功値として読めるが、不一致で失敗したときには値を取得できない。</summary>
    [Fact]
    public void 再帰先のnull成功値を失敗と区別して返します()
    {
        var tested = ArrangeFor再帰先のnull成功値を失敗と区別して返します(childValue: null);

        var success = tested.Parse(new Cursol("a!"));
        var failure = tested.Parse(new Cursol("!"));

        success.IsSuccess.Should().BeTrue();
        success.Parsed.Should().BeNull();
        success.Cursol.Index.Should().Be(1);
        failure.IsSuccess.Should().BeFalse();
        var readFailure = () => failure.Parsed;
        readFailure.Should().Throw<InvalidOperationException>();
    }

    /// <summary>一文字を消費して指定値を返す子を、解析時に作ります。</summary>
    /// <param name="childValue">子の成功時の値。</param>
    static RecursiveParser<string?> ArrangeFor再帰先のnull成功値を失敗と区別して返します(string? childValue)
        => new(() =>
                ParserConverter.Create<string?, char>(new CharParser('a'), _ => childValue));

    /// <summary>シーケンスが再帰要素の手前で失敗すると、再帰先の取得関数は呼ばれない。</summary>
    [Fact]
    public void シーケンスが先に失敗した場合は再帰getterを評価しません()
    {
        var (tested, getterCalls) = ArrangeForシーケンスが先に失敗した場合は再帰getterを評価しません();

        tested.Parse(new Cursol("!")).IsSuccess.Should().BeFalse();
        getterCalls().Should().Be(0);
    }

    /// <summary>後ろの子を取得した回数を記録する二要素のシーケンスを使います。</summary>
    static (SequenceParser<char, char> Tested, Func<int> GetterCalls) ArrangeForシーケンスが先に失敗した場合は再帰getterを評価しません()
    {
        var (recursive, getterCalls) = RecursiveParserTestData.ArrangeWithCountingGetter<char>(_ => new CharParser('b'));
        return (new(new CharParser('a'), recursive), getterCalls);
    }

    /// <summary>再帰先の取得関数が毎回別の変換規則を作ると、各試行でその回の規則を使う。</summary>
    [Fact]
    public void 再帰getterが毎回作る変換パーサーもその呼び出しの定義を使います()
    {
        var (tested, getterCalls) = ArrangeFor再帰getterが毎回作る変換パーサーもその呼び出しの定義を使います();

        var result = tested.Parse(new Cursol("aあ!"));
        result.Parsed.Should().Equal('A', 'あ');
        result.Cursol.Index.Should().Be(2);
        getterCalls().Should().Be(3);
    }

    /// <summary>取得するたびに異なる一文字を照合し、値を大文字に変換する子を用意します。</summary>
    static (ZeroOrMoreParser<char> Tested, Func<int> GetterCalls) ArrangeFor再帰getterが毎回作る変換パーサーもその呼び出しの定義を使います()
    {
        var (recursive, getterCalls) =
            ArrangeChangingCharGetter(character => new ParserConverter<char, char>(new CharParser(character), char.ToUpper));
        return (new(recursive), getterCalls);
    }

    /// <summary>取得した子が成功すれば、再帰パーサーの値とカーソルは子を直接呼んだ結果に一致する。</summary>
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

    /// <summary>同じ子を単体でも再帰パーサー経由でも呼べるようにします。</summary>
    static (RecursiveParser<char> Tested, CharParser Child) ArrangeFor内部パーサーと同じように成功します()
    {
        var child = new CharParser('p');
        return (new(() => child), child);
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

    /// <summary>消費して失敗する子を解析の開始時に作ります。</summary>
    static RecursiveParser<char> ArrangeFor子が消費した位置で失敗します()
        => new(() => new ConsumingFailureCharParser());

    /// <summary>反復では失敗する最後の試行も含め毎回再帰先を取得し、各位置で異なる子を使用できる。</summary>
    [Fact]
    public void 組み合わせの各呼び出しでgetterを評価しその時のパーサーを使います()
    {
        var (tested, getterCalls) = ArrangeFor組み合わせの各呼び出しでgetterを評価しその時のパーサーを使います();

        var result = tested.Parse(new Cursol("aあ!"));

        result.Parsed.Should().Equal('a', 'あ');
        result.Cursol.Index.Should().Be(2);
        getterCalls().Should().Be(3);
    }

    /// <summary>取得回数に応じて異なる一文字を照合する子を用意します。</summary>
    static (ZeroOrMoreParser<char> Tested, Func<int> GetterCalls) ArrangeFor組み合わせの各呼び出しでgetterを評価しその時のパーサーを使います()
    {
        var (recursive, getterCalls) = ArrangeChangingCharGetter(character => new CharParser(character));
        return (new(recursive), getterCalls);
    }

    /// <summary>最初の取得では a、以降は あ を読む再帰先を作り、取得回数を記録します。</summary>
    /// <param name="createChild">取得順に決まった入力文字から、実際に使う子を作る関数。</param>
    static (RecursiveParser<char> Parser, Func<int> CountCalls) ArrangeChangingCharGetter(
        Func<char, Parser<char>> createChild)
        => RecursiveParserTestData.ArrangeWithCountingGetter(count => createChild(count == 1 ? 'a' : 'あ'));
}
