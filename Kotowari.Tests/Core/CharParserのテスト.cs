using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>指定した一文字の照合、大小文字の扱い、派生型を組み合わせたときの解析を検証する。</summary>
public class CharParserのテスト
{
    /// <summary>小文字の p だけに一致する既定のパーサー。</summary>
    readonly CharParser tested;

    /// <summary>既定のパーサーに一致する開始カーソル。</summary>
    readonly Cursol start;

    /// <summary>各テストに小文字の p を読むパーサーを用意します。</summary>
    public CharParserのテスト()
    {
        tested = new('p');
        start = new("public");
    }

    /// <summary>入力の先頭が指定文字 p なら解析に成功する。</summary>
    [Fact]
    public void 指定した文字の読み込みに成功します()
    {
        tested.Parse(start).IsSuccess.Should().BeTrue();
    }

    /// <summary>照合に成功した入力の先頭文字 p を解析値として返す。</summary>
    [Fact]
    public void 指定した文字を読み込みます()
    {
        tested.Parse(start).Parsed.Should().Be('p');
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
        tested.Parse(start).Cursol.Index.Should().Be(1);
    }

    /// <summary>大小文字の指定を省略すると、指定文字と大小が異なる入力には一致しません。</summary>
    /// <param name="character">照合対象の大文字または小文字。</param>
    /// <param name="input">大小が反対の文字から始まる入力。</param>
    [Theory]
    [InlineData('p', "Public")]
    [InlineData('P', "public")]
    public void 大文字小文字の指定を省略すると大小が異なる文字に一致しません(char character, string input)
    {
        var tested = new CharParser(character);

        tested.Parse(new Cursol(input)).IsSuccess.Should().BeFalse();
    }

    /// <summary>大小文字を区別しない場合は、指定文字と大小が異なる入力にも一致します。</summary>
    /// <param name="character">照合対象の大文字または小文字。</param>
    /// <param name="input">大小が反対の文字から始まる入力。</param>
    [Theory]
    [InlineData('p', "Public")]
    [InlineData('P', "public")]
    public void 大文字小文字を区別しないと大小が異なる文字にも一致します(char character, string input)
    {
        var tested = new CharParser(character, ignoreCase: true);

        tested.Parse(new Cursol(input)).IsSuccess.Should().BeTrue();
    }

    /// <summary>大小文字を区別せずに一致したときも、解析値は入力側の文字です。</summary>
    /// <param name="character">照合対象の大文字または小文字。</param>
    /// <param name="input">大小が反対の文字から始まる入力。</param>
    /// <param name="expected">入力で実際に使われた文字。</param>
    [Theory]
    [InlineData('p', "Public", 'P')]
    [InlineData('P', "public", 'p')]
    public void 大文字小文字を区別しないときも入力側の表記を返します(
        char character,
        string input,
        char expected)
    {
        var tested = new CharParser(character, ignoreCase: true);

        tested.Parse(new Cursol(input)).Parsed.Should().Be(expected);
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
        var (tested, parser) = ArrangeFor組み合わせから呼んでも派生文字パーサーの処理と基底実装を使います(alternative: 'b');

        var result = tested.Parse(new Cursol("ab!"));

        result.Parsed.Should().Equal('A', 'b');
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(3);
    }

    /// <summary>派生文字パーサーを反復内の選択に組み込みます。</summary>
    /// <param name="alternative">派生型の子が読み取らない選択肢の文字。</param>
    static (ZeroOrMoreParser<char> Tested, UpperCaseCharParser Parser) ArrangeFor組み合わせから呼んでも派生文字パーサーの処理と基底実装を使います(char alternative)
    {
        var parser = new UpperCaseCharParser();
        var tested =
            new ZeroOrMoreParser<char>(
                new OrParser<char>(parser, new CharParser(alternative)));
        return (tested, parser);
    }
}
