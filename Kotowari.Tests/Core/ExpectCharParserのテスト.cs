using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>除外対象が一致しないときだけ開始位置から一文字読む否定パーサーを検証する。</summary>
public class ExpectCharParserのテスト
{
    /// <summary>反復内の否定パーサーでも派生型の大文字化を使い、終了を決める失敗時も呼び出す。</summary>
    [Fact]
    public void 組み合わせから呼んでも派生否定パーサーの処理と基底実装を使います()
    {
        var parser = new UpperCaseExpectCharParser();
        var tested = new ZeroOrMoreParser<char>(parser);

        var result = tested.Parse(new Cursol("ab!"));

        result.Parsed.Should().Equal('A', 'B');
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(3);
    }

    /// <summary>子が二文字進んで失敗しても、その位置ではなく元の先頭から一文字だけ消費する。</summary>
    [Fact]
    public void 否定対象が消費して失敗しても自身の開始位置から一文字だけ読みます()
    {
        var tested = new ExpectCharParser(new ConsumingFailureCharParser());

        var result = tested.Parse(new Cursol("あb"));

        result.Parsed.Should().Be('あ');
        result.Cursol.Index.Should().Be(1);
    }

    /// <summary>先頭の p が除外対象 a に一致しないので解析に成功する。</summary>
    [Fact]
    public void 指定していない文字の読み込みに成功します()
    {
        var cursol = new Cursol("public");
        var tested = new ExpectCharParser(
            new CharParser('a'));

        tested.Parse(cursol).IsSuccess.Should().BeTrue();
    }

    /// <summary>除外対象 a と異なる先頭文字 p を値として取得できる。</summary>
    [Fact]
    public void 指定していない文字を読み込みます()
    {
        var cursol = new Cursol("public");
        var tested = new ExpectCharParser(
            new CharParser('a'));

        tested.Parse(cursol).Parsed.Should().Be('p');
    }

    /// <summary>先頭の p が除外対象に一致すれば解析に失敗する。</summary>
    [Fact]
    public void 指定した文字の読み込みに失敗します()
    {
        var cursol = new Cursol("public");
        var tested = new ExpectCharParser(
            new CharParser('p'));

        tested.Parse(cursol).IsSuccess.Should().BeFalse();
    }

    /// <summary>除外対象でない文字を読んだ後のカーソルは一文字進む。</summary>
    [Fact]
    public void 読み込みに成功した場合にその分進んだカーソルを返します()
    {
        var tested = new ExpectCharParser(
            new CharParser('a'));

        var cursol = tested.Parse(new Cursol("public")).Cursol;

        cursol.Index.Should().Be(1);
    }

    /// <summary>除外対象に一致しないとき、解析値には入力にある p 自身が入る。</summary>
    [Fact]
    public void 読み込みに成功した場合に読み込んだ文字を返します()
    {
        var tested = new ExpectCharParser(
            new CharParser('a'));

        tested.Parse(new Cursol("public")).Parsed.Should().Be('p');
    }
}
