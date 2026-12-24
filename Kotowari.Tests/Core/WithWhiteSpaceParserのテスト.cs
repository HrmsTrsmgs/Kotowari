using AwesomeAssertions;
using Marimo.Kotowari.Core;

using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>前置空白を読み飛ばした後の子の結果と、空白規則が進まない場合の扱いを検証する。</summary>
public class WithWhiteSpaceParserのテスト
{
    /// <summary>先頭の下線を読み飛ばした後、子が一文字を消費して返した null を成功値として保持する。</summary>
    [Fact]
    public void 子のnull成功値を保持します()
    {
        var tested = ArrangeFor子のnull成功値を保持します(childValue: null);

        var result = tested.Parse(new Cursol("__a!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeNull();
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>下線を先に読み飛ばし、その後で指定の値を返す子を実行します。</summary>
    /// <param name="childValue">子の成功時の値。</param>
    static WithWhiteSpaceParser<string?> ArrangeFor子のnull成功値を保持します(string? childValue)
        => new(
            new CharParser('_'),
            ParserConverter.Create<string?, char>(new CharParser('a'), _ => childValue));

    /// <summary>先頭空白の規則が位置を進めず成功すると、繰り返す前に InvalidOperationException を投げる。</summary>
    [Fact]
    public void 空白が入力を消費せず成功したら例外を投げます()
    {
        var tested = ArrangeFor空白が入力を消費せず成功したら例外を投げます();
        var parse = () => tested.Parse(new Cursol("a"));

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>先頭で無消費成功する空白規則と、その後ろで文字を読む子を用意します。</summary>
    static WithWhiteSpaceParser<char> ArrangeFor空白が入力を消費せず成功したら例外を投げます()
        => new(
            CallbackCharParser.SucceedWithoutConsumingOnce(' '),
            new CharParser('a'));

    /// <summary>空白の判定を入力順に一度ずつ実行し、最初の不一致または終端の番兵で止めます。</summary>
    [Theory]
    [InlineData("x", "x")]
    [InlineData("__x!", "__x")]
    [InlineData("__", "__\0")]
    [InlineData("", "\0")]
    public void 空白条件を最初の不一致まで一度ずつ呼びます(string input, string expectedCalls)
    {
        var (tested, calls) = ArrangeWithTrackingWhiteSpace(it => it == '_');

        tested.Parse(new Cursol(input));

        calls.Should().Equal(expectedCalls);
    }

    /// <summary>終端の番兵を受理する条件が進めない場合、番兵を二重に判定せずに例外を投げます。</summary>
    [Fact]
    public void 終端で空白条件が成功したら再判定せずに例外を投げます()
    {
        var (tested, calls) = ArrangeWithTrackingWhiteSpace(_ => true);

        var parse = () => tested.Parse(new Cursol("__"));

        parse.Should().Throw<InvalidOperationException>();
        calls.Should().Equal('_', '_', '\0');
    }

    /// <summary>先頭より前の番兵を空白として受理し、実入力へカーソルを進められます。</summary>
    [Fact]
    public void 先頭より前の番兵を受理して実入力から子を読みます()
    {
        var tested = ArrangeWithWhiteSpaceBeforeX(new ConditionalCharParser(it => it is '\0' or '_'));
        var start = new Cursol("__x!").GoFoward(-2);

        tested.Parse(start).Cursol.Index.Should().Be(3);
    }

    /// <summary>文書を持たない既定のカーソルは、空白の条件を呼ぶ前に読み取り時の例外になります。</summary>
    [Fact]
    public void 既定のカーソルからは空白を読み取れません()
    {
        var tested = ArrangeWithWhiteSpaceBeforeX(new ConditionalCharParser(_ => throw new InvalidOperationException()));

        var parse = () => tested.Parse(default);

        parse.Should().Throw<NullReferenceException>();
    }

    /// <summary>派生型が上書きした空白規則で下線を読み飛ばしてから、子を読みます。</summary>
    [Fact]
    public void 空白パーサーの派生型が上書きした規則を使います()
    {
        var tested = ArrangeWithWhiteSpaceBeforeX(new UnderscoreWhiteSpaceParser());

        tested.Parse(new Cursol("__x!")).Cursol.Index.Should().Be(3);
    }

    /// <summary>指定した前置空白だけを読み飛ばし、その直後の半角スペースを子の成功値として返します。</summary>
    [Fact]
    public void 前置空白規則が受理しない半角スペースを子が読みます()
    {
        var tested =
            new WithWhiteSpaceParser<char>(new ConditionalCharParser(it => it == '#'), new CharParser(' '));

        var result = tested.Parse(new Cursol("## !"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(' ');
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>Unicode 空白を読み飛ばし、空白ではない文字で止まります。</summary>
    /// <param name="input">空白と子が読む文字を含む入力。</param>
    /// <param name="expectedIndex">解析後に期待する位置。</param>
    /// <param name="expectedSuccess">子の解析が成功するかどうか。</param>
    [Theory]
    [InlineData(" x", 2, true)]
    [InlineData(" \u00a0\u2003x", 4, true)]
    [InlineData(" \t\u2003 x", 5, true)]
    [InlineData(" \u200bx", 1, false)]
    public void 標準の空白条件はUnicode空白だけを読み飛ばします(string input, int expectedIndex, bool expectedSuccess)
    {
        var tested = ArrangeWithWhiteSpaceBeforeX(new ConditionalCharParser(char.IsWhiteSpace));

        var result = tested.Parse(new Cursol(input));

        result.IsSuccess.Should().Be(expectedSuccess);
        result.Cursol.Index.Should().Be(expectedIndex);
    }

    /// <summary>空白だけの入力を終端まで読み、空の単語を解析します。</summary>
    /// <param name="input">空白だけの入力。</param>
    /// <param name="expectedIndex">空白を読み終えた位置。</param>
    [Theory]
    [InlineData(" ", 1)]
    [InlineData(" \t\r\n\v\f", 6)]
    [InlineData(" \u2003", 2)]
    public void 標準の空白条件は空白だけの入力を終端まで読みます(string input, int expectedIndex)
    {
        var tested = ArrangeFor標準の空白条件は空白だけの入力を終端まで読みます();

        var result = tested.Parse(new Cursol(input));

        result.IsSuccess.Should().BeTrue();
        result.Cursol.Index.Should().Be(expectedIndex);
    }

    /// <summary>標準の空白規則と空の単語を読む子を用意します。</summary>
    /// <returns>先頭の標準空白を読み飛ばして空の単語を読むパーサー。</returns>
    static WithWhiteSpaceParser<string> ArrangeFor標準の空白条件は空白だけの入力を終端まで読みます()
        => new(new ConditionalCharParser(char.IsWhiteSpace), new WordParser(""));

    /// <summary>複合デリゲートの各判定を終端まで順に実行します。</summary>
    [Fact]
    public void 複合空白条件の各判定を省略しません()
    {
        var (tested, calls) = ArrangeFor複合空白条件の各判定を省略しません();

        tested.Parse(new Cursol("  "));

        calls.Should().Equal(' ', ' ', '\0');
    }

    /// <summary>判定した文字を記録する複合空白規則と、その後に x を読む子を用意します。</summary>
    /// <returns>パーサーと、判定した文字の記録。</returns>
    static (WithWhiteSpaceParser<char> Parser, List<char> Calls) ArrangeFor複合空白条件の各判定を省略しません()
    {
        var calls = new List<char>();
        Func<char, bool> record = it => { calls.Add(it); return false; };
        var tested = ArrangeWithWhiteSpaceBeforeX(new ConditionalCharParser(record + char.IsWhiteSpace));
        return (tested, calls);
    }

    /// <summary>基底型へ渡す条件とは異なる空白規則で下線を読みます。</summary>
    sealed class UnderscoreWhiteSpaceParser() : ConditionalCharParser(_ => false)
    {
        /// <summary>下線一文字を消費し、それ以外では元の位置で失敗する規則。</summary>
        readonly CharParser underscore = new('_');

        /// <inheritdoc/>
        protected override bool TryParseCore(Cursol start, out Cursol next, out char parsed)
            => TryParseChild(underscore, start, out next, out parsed);
    }

    /// <summary>各入力文字を記録してから、指定された条件で空白かを判定する規則を用意します。</summary>
    static (WithWhiteSpaceParser<char> Parser, List<char> Calls) ArrangeWithTrackingWhiteSpace(Func<char, bool> condition)
    {
        var calls = new List<char>();
        var parser =
            ArrangeWithWhiteSpaceBeforeX(
                new ConditionalCharParser(it =>
                {
                    calls.Add(it);
                    return condition(it);
                }));

        return (parser, calls);
    }

    /// <summary>指定された空白規則の直後から x を読むパーサーを用意します。</summary>
    static WithWhiteSpaceParser<char> ArrangeWithWhiteSpaceBeforeX(Parser<char> whiteSpace)
        => new(whiteSpace, new CharParser('x'));
}
