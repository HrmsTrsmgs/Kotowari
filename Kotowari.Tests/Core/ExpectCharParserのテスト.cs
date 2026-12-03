using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>除外対象が一致しないときだけ開始位置から一文字読む否定パーサーを検証する。</summary>
public class ExpectCharParserのテスト
{
    /// <summary>文字 a を除外して他の文字を読み取るパーサー。</summary>
    readonly ExpectCharParser tested;

    /// <summary>先頭が既定の除外対象に一致しない開始カーソル。</summary>
    readonly Cursol start;

    /// <summary>各テストに共通の設定でパーサーを用意します。</summary>
    public ExpectCharParserのテスト()
    {
        tested = ArrangeExcluding('a');
        start = new("public");
    }

    /// <summary>反復内の否定パーサーでも派生型の大文字化を使い、終了を決める失敗時も呼び出す。</summary>
    [Fact]
    public void 組み合わせから呼んでも派生否定パーサーの処理と基底実装を使います()
    {
        var (tested, parser) = ArrangeFor組み合わせから呼んでも派生否定パーサーの処理と基底実装を使います();

        var result = tested.Parse(new Cursol("ab!"));

        result.Parsed.Should().Equal('A', 'B');
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(3);
    }

    /// <summary>派生否定パーサーを反復の子にします。</summary>
    static (ZeroOrMoreParser<char> Tested, UpperCaseExpectCharParser Parser) ArrangeFor組み合わせから呼んでも派生否定パーサーの処理と基底実装を使います()
    {
        var parser = new UpperCaseExpectCharParser();
        var tested = new ZeroOrMoreParser<char>(parser);
        return (tested, parser);
    }

    /// <summary>子が二文字進んで失敗しても、その位置ではなく元の先頭から一文字だけ消費する。</summary>
    [Fact]
    public void 否定対象が消費して失敗しても自身の開始位置から一文字だけ読みます()
    {
        var negatingConsumingFailure = ArrangeFor否定対象が消費して失敗しても自身の開始位置から一文字だけ読みます();

        var result = negatingConsumingFailure.Parse(new Cursol("あb"));

        result.Parsed.Should().Be('あ');
        result.Cursol.Index.Should().Be(1);
    }

    /// <summary>入力を消費してから失敗する子を除外対象にします。</summary>
    static ExpectCharParser ArrangeFor否定対象が消費して失敗しても自身の開始位置から一文字だけ読みます()
        => new(new ConsumingFailureCharParser());

    /// <summary>先頭の p が除外対象 a に一致しないので解析に成功する。</summary>
    [Fact]
    public void 指定していない文字の読み込みに成功します()
    {
        tested.Parse(start).IsSuccess.Should().BeTrue();
    }

    /// <summary>除外対象 a と異なる先頭文字 p を値として取得できる。</summary>
    [Fact]
    public void 指定していない文字を読み込みます()
    {
        tested.Parse(start).Parsed.Should().Be('p');
    }

    /// <summary>先頭の p が除外対象に一致すれば解析に失敗する。</summary>
    [Fact]
    public void 指定した文字の読み込みに失敗します()
    {
        var excludingP = ArrangeExcluding('p');

        excludingP.Parse(start).IsSuccess.Should().BeFalse();
    }

    /// <summary>除外対象でない文字を読んだ後のカーソルは一文字進む。</summary>
    [Fact]
    public void 読み込みに成功した場合にその分進んだカーソルを返します()
    {
        var cursol = tested.Parse(start).Cursol;

        cursol.Index.Should().Be(1);
    }

    /// <summary>指定文字だけを除外する否定パーサーを作ります。</summary>
    /// <param name="excluded">一致すれば否定パーサーを失敗させる文字。</param>
    static ExpectCharParser ArrangeExcluding(char excluded)
        => new(new CharParser(excluded));
}
