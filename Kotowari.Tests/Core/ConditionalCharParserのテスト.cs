using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>現在の文字が述語を満たすかによって、一文字の照合がどう決まるかを検証する。</summary>
public class ConditionalCharParserのテスト
{
    /// <summary>条件を満たす先頭文字 p を読むパーサー。</summary>
    readonly ConditionalCharParser tested;

    /// <summary>先頭が述語に一致する既定の開始カーソル。</summary>
    readonly Cursol start;

    /// <summary>各テストに共通の設定でパーサーを用意します。</summary>
    public ConditionalCharParserのテスト()
    {
        tested = new(it => it == 'p');
        start = new("public");
    }

    /// <summary>先頭文字が述語を満たせば一文字の解析に成功する。</summary>
    [Fact]
    public void 指定した文字の読み込みに成功します()
    {
        tested.Parse(start).IsSuccess.Should().BeTrue();
    }

    /// <summary>述語に一致した p を解析値として返す。</summary>
    [Fact]
    public void 指定した文字を読み込みます()
    {
        tested.Parse(start).Parsed.Should().Be('p');
    }

    /// <summary>先頭文字が述語を満たさなければ解析に失敗する。</summary>
    [Fact]
    public void 指定していない文字の読み込みに失敗します()
    {
        var cursol = new Cursol("internal");

        tested.Parse(cursol).IsSuccess.Should().BeFalse();
    }

    /// <summary>述語に一致した一文字の直後を次の入力位置として返す。</summary>
    [Fact]
    public void 読み込みに成功した場合にその分進んだカーソルを返します()
    {
        tested.Parse(start).Cursol.Index.Should().Be(1);
    }
}
