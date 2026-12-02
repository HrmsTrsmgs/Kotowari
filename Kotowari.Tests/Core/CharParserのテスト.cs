using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>指定した一文字の照合、大小文字の扱い、派生型を組み合わせたときの解析を検証する。</summary>
public class CharParserのテスト
{
    /// <summary>小文字の p だけに一致する既定のパーサー。</summary>
    readonly CharParser tested;

    /// <summary>小文字の p を大小文字の区別なしで読むパーサー。</summary>
    readonly CharParser ignoreCaseLowercase;

    /// <summary>大文字の P を大小文字の区別なしで読むパーサー。</summary>
    readonly CharParser ignoreCaseUppercase;

    /// <summary>各テストに共通の設定でパーサーを用意します。</summary>
    public CharParserのテスト()
    {
        tested = new('p');
        ignoreCaseLowercase = new('p', true);
        ignoreCaseUppercase = new('P', true);
    }

    /// <summary>入力の先頭が指定文字 p なら解析に成功する。</summary>
    [Fact]
    public void 指定した文字の読み込みに成功します()
    {
        var cursol = new Cursol("public");

        tested.Parse(cursol).IsSuccess.Should().BeTrue();
    }

    /// <summary>照合に成功した入力の先頭文字 p を解析値として返す。</summary>
    [Fact]
    public void 指定した文字を読み込みます()
    {
        var cursol = new Cursol("public");

        tested.Parse(cursol).Parsed.Should().Be('p');
    }

    /// <summary>指定した p と入力の先頭文字が異なれば解析に失敗する。</summary>
    [Fact]
    public void 指定していない文字の読み込みに失敗します()
    {
        var cursol = new Cursol("internal");

        tested.Parse(cursol).IsSuccess.Should().BeFalse();
    }

    /// <summary>一文字の照合に成功すると次に読む位置は1になる。</summary>
    [Fact]
    public void 読み込みに成功した場合にその分進んだカーソルを返します()
    {
        var cursol = new Cursol("public");

        tested.Parse(cursol).Cursol.Index.Should().Be(1);
    }

    /// <summary>通常の照合では小文字 p の指定に大文字 P は一致しない。</summary>
    [Fact]
    public void IgnoreCaseでない場合に小文字指定の場合に大文字を区別します()
    {
        var cursol = new Cursol("Public");

        tested.Parse(cursol).IsSuccess.Should().BeFalse();
    }

    /// <summary>通常の照合では大文字 P の指定に小文字 p は一致しない。</summary>
    [Fact]
    public void IgnoreCaseでない場合に大文字指定の場合に小文字を区別します()
    {
        var cursol = new Cursol("public");
        var uppercase = new CharParser('P');

        uppercase.Parse(cursol).IsSuccess.Should().BeFalse();
    }

    /// <summary>大小文字を区別しないときは小文字 p の指定で大文字 P に一致する。</summary>
    [Fact]
    public void IgnoreCaseで小文字指定でも大文字を識別します()
    {
        var cursol = new Cursol("Public");

        ignoreCaseLowercase.Parse(cursol).IsSuccess.Should().BeTrue();
    }

    /// <summary>大小文字を区別しないときは大文字 P の指定で小文字 p に一致する。</summary>
    [Fact]
    public void IgnoreCaseで大文字指定でも小文字を識別します()
    {
        var cursol = new Cursol("public");

        ignoreCaseUppercase.Parse(cursol).IsSuccess.Should().BeTrue();
    }

    /// <summary>小文字指定で大文字に一致した結果には、入力側の大文字を保持する。</summary>
    [Fact]
    public void IgnoreCaseで小文字指定の場合に実際に識別した文字を結果とします()
    {
        var cursol = new Cursol("Public");

        ignoreCaseLowercase.Parse(cursol).Parsed.Should().Be('P');
    }

    /// <summary>大文字指定で小文字に一致した結果には、入力側の小文字を保持する。</summary>
    [Fact]
    public void IgnoreCaseで大文字指定の場合に実際に識別した文字を結果とします()
    {
        var cursol = new Cursol("public");

        ignoreCaseUppercase.Parse(cursol).Parsed.Should().Be('p');
    }

    /// <summary>ASCII・アクセント付き英字・ひらがなのいずれも先頭の一文字を返し、位置が一つ進む。</summary>
    /// <param name="input">解析に渡す入力文字列。</param>
    /// <param name="first">先頭に一致するはずの文字。</param>
    [Theory]
    [InlineData("ab", 'a')]
    [InlineData("éb", 'é')]
    [InlineData("あb", 'あ')]
    public void 文字列入力を同じ文字パーサーで読み込めます(string input, char first)
    {
        Parser<char> tested = new CharParser(first);

        var result = tested.Parse(new Cursol(input));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(first);
        result.Cursol.Index.Should().Be(1);
    }

    /// <summary>反復内の選択から派生文字パーサーを呼んでも、基底の照合と派生型の大文字化がどちらも働く。</summary>
    [Fact]
    public void 組み合わせから呼んでも派生文字パーサーの処理と基底実装を使います()
    {
        var parser = new UpperCaseCharParser();
        var tested = new ZeroOrMoreParser<char>(
            new OrParser<char>(parser, new CharParser('b')));

        var result = tested.Parse(new Cursol("ab!"));

        result.Parsed.Should().Equal('A', 'b');
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(3);
    }
}
