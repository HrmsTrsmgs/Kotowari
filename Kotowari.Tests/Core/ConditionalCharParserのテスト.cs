using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>現在の文字が述語を満たすかによって、一文字の照合がどう決まるかを検証する。</summary>
public class ConditionalCharParserのテスト
{
    /// <summary>先頭文字が述語を満たせば一文字の解析に成功する。</summary>
    [Fact]
    public void 指定した文字の読み込みに成功します()
    {
        var cursol = new Cursol("public");
        var tested = new ConditionalCharParser(c => c == 'p');

        tested.Parse(cursol).IsSuccess.Should().BeTrue();
    }

    /// <summary>述語に一致した p を解析値として返す。</summary>
    [Fact]
    public void 指定した文字を読み込みます()
    {
        var cursol = new Cursol("public");
        var tested = new ConditionalCharParser(c => c == 'p');

        tested.Parse(cursol).Parsed.Should().Be('p');
    }

    /// <summary>先頭文字が述語を満たさなければ解析に失敗する。</summary>
    [Fact]
    public void 指定していない文字の読み込みに失敗します()
    {
        var cursol = new Cursol("internal");
        var tested = new ConditionalCharParser(c => c == 'p');

        tested.Parse(cursol).IsSuccess.Should().BeFalse();
    }

    /// <summary>述語に一致した一文字の直後を次の入力位置として返す。</summary>
    [Fact]
    public void 読み込みに成功した場合にその分進んだカーソルを返します()
    {
        var cursol = new Cursol("public");
        var tested = new ConditionalCharParser(c => c == 'p');

        tested.Parse(cursol).Cursol.Index.Should().Be(1);
    }
}
