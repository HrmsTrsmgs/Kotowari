using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>子の成功値に対する変換、位置と失敗の引き継ぎ、派生変換の呼び出しを検証する。</summary>
public class ParserConverterのテスト
{
    /// <summary>単語 123 の成功値を整数に変換する、このテスト用のパーサー。</summary>
    ParserConverter<string, int> Tested { get; }

    /// <summary>各ケースに、単語 123 を照合して整数に変えるパーサーを用意する。</summary>
    public ParserConverterのテスト()
        => Tested = ParserConverter.Create(new WordParser("123"), int.Parse);

    /// <summary>子が null を返して成功したときも変換関数を通し、子と同じ位置まで消費する。</summary>
    [Fact]
    public void 子のnull成功値を変換関数に渡します()
    {
        var tested = ArrangeFor子のnull成功値を変換関数に渡します(childValue: null, it => it is null ? "null" : it);

        var result = tested.Parse(new Cursol("a!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be("null");
        result.Cursol.Index.Should().Be(1);
    }

    /// <summary>一文字を消費して指定値を返す子に変換を追加します。</summary>
    /// <param name="childValue">子の成功値。</param>
    /// <param name="convert">子の成功値に適用する変換。</param>
    static ParserConverter<string?, string> ArrangeFor子のnull成功値を変換関数に渡します(string? childValue, Func<string?, string> convert)
        => ParserConverter.Create<string, string?>(
            ParserConverter.Create<string?, char>(new CharParser('a'), _ => childValue),
            convert);

    /// <summary>反復から派生変換パーサーを使っても結果の加算が働き、失敗となる末尾まで試行する。</summary>
    [Fact]
    public void 組み合わせから呼んでも派生変換パーサーの処理と基底実装を使います()
    {
        var (tested, parser) = ArrangeFor組み合わせから呼んでも派生変換パーサーの処理と基底実装を使います();

        var result = tested.Parse(new Cursol("aa!"));

        result.Parsed.Should().Equal(98, 98);
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(3);
    }

    /// <summary>読み取った文字の値を加算する派生変換パーサーを反復の子にします。</summary>
    static (ZeroOrMoreParser<int> Tested, IncrementingParserConverter Parser) ArrangeFor組み合わせから呼んでも派生変換パーサーの処理と基底実装を使います()
    {
        var parser = new IncrementingParserConverter();
        var tested = new ZeroOrMoreParser<int>(parser);
        return (tested, parser);
    }

    /// <summary>空白規則を指定しても派生変換パーサーの変換処理を保持します。</summary>
    [Fact]
    public void 空白規則を指定しても派生変換パーサーの処理を使います()
    {
        var (parser, whiteSpace) = ArrangeFor空白規則を指定しても派生変換パーサーの処理を使います();
        var tested = parser.WithWhiteSpace(whiteSpace);

        var result = tested.Parse(new Cursol("a "));

        result.Parsed.Should().Be(98);
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>独自の解析結果を返す派生パーサーと半角スペースの空白規則を用意します。</summary>
    static (IncrementingParserConverter Parser, CharParser WhiteSpace) ArrangeFor空白規則を指定しても派生変換パーサーの処理を使います()
        => (new(), new(' '));

    /// <summary>再帰先を介しても、試行ごとに派生変換パーサーを取得し、上書きした加算を使う。</summary>
    [Fact]
    public void 再帰getterが返す派生変換パーサーも上書きされた処理を使います()
    {
        var (tested, parser, getterCalls) = ArrangeFor再帰getterが返す派生変換パーサーも上書きされた処理を使います();

        var result = tested.Parse(new Cursol("aa!"));

        result.Parsed.Should().Equal(98, 98);
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(3);
        getterCalls().Should().Be(3);
    }

    /// <summary>派生変換パーサーを再帰先に置き、参照が取得された回数を記録します。</summary>
    static (ZeroOrMoreParser<int> Tested, IncrementingParserConverter Parser, Func<int> GetterCalls) ArrangeFor再帰getterが返す派生変換パーサーも上書きされた処理を使います()
    {
        var parser = new IncrementingParserConverter();
        var (recursive, getterCalls) = RecursiveParserTestData.ArrangeWithCountingGetter<int>(_ => parser);
        return (new(recursive), parser, getterCalls);
    }

    /// <summary>指定した単語 123 が一致した場合は、変換付きでも成功する。</summary>
    [Fact]
    public void 指定したパーサーと同じ条件で成功します()
        => Tested.Parse(new Cursol("123")).IsSuccess.Should().BeTrue();

    /// <summary>最後の文字が異なる 124 は、変換前の単語と同じく失敗する。</summary>
    [Fact]
    public void 指定したパーサーと同じ条件で失敗します()
        => Tested.Parse(new Cursol("124")).IsSuccess.Should().BeFalse();

    /// <summary>一致した単語を整数に変換し、文字列ではなく数値123として返す。</summary>
    [Fact]
    public void 指定した通り変換がなされます()
        => Tested.Parse(new Cursol("123")).Parsed.Should().Be(123);

    /// <summary>変換に成功した結果の位置は単語三文字の直後である。</summary>
    [Fact]
    public void 成功した時はカーソルが進みます()
        => Tested.Parse(new Cursol("123")).Cursol.Index.Should().Be(3);

    /// <summary>子の単語が一致しなければ、変換付きパーサーは先頭の位置を返す。</summary>
    [Fact]
    public void 失敗した時はカーソルが進みません()
        => Tested.Parse(new Cursol("124")).Cursol.Index.Should().Be(0);
}
