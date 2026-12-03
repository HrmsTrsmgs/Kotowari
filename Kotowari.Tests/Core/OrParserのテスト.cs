using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>選択候補の試行順、最初の成功値、候補間の巻き戻しと派生型への委譲を検証する。</summary>
public class OrParserのテスト
{
    /// <summary>先頭の候補 abc を、短い候補 ab より優先する選択。</summary>
    readonly OrParser<string> tested;

    /// <summary>既定の子が先頭で一度成功する開始カーソル。</summary>
    readonly Cursol start;

    /// <summary>候補の間や末尾で半角スペースを読み飛ばす規則。</summary>
    readonly CharParser spaces = new(' ');

    /// <summary>各テストに共通の設定でパーサーを用意します。</summary>
    public OrParserのテスト()
    {
        tested = new(new WordParser("abc"), new WordParser("ab"));
        start = new("abc");
    }

    /// <summary>最初の候補が null を返して成功したら、後続の代替値ではなく null を保持する。</summary>
    [Fact]
    public void 一つ目の要素がnullで成功したら失敗と区別してその値を返します()
    {
        var tested = ArrangeFor一つ目の要素がnullで成功したら失敗と区別してその値を返します(firstValue: null, secondValue: "fallback");

        var result = tested.Parse(new Cursol("abc!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeNull();
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>同じ入力に一致して異なる値を返す二つの候補を作ります。</summary>
    /// <param name="firstValue">最初の候補の成功値。</param>
    /// <param name="secondValue">後続候補の成功値。</param>
    static OrParser<string?> ArrangeFor一つ目の要素がnullで成功したら失敗と区別してその値を返します(string? firstValue, string secondValue)
        => new(
            ParserConverter.Create<string?, string>(new WordParser("abc"), _ => firstValue),
            ParserConverter.Create<string?, string>(new WordParser("abc"), _ => secondValue));

    /// <summary>先頭の候補が入力に一致した時点で選択全体は成功する。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したら成功です()
    {
        tested.Parse(start).IsSuccess.Should().BeTrue();
    }

    /// <summary>先頭の単語が一致したら、空白規則の有無にかかわらず短い後続候補は試さず、最初の単語を返す。</summary>
    /// <param name="withWhiteSpace">選択に空白規則を指定する場合は true。</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 一つ目の要素のパースに成功したら後続候補を試さず一つ目の要素を返します(bool withWhiteSpace)
    {
        var (choice, wasSecondTried) = ArrangeFor一つ目の要素のパースに成功したら後続候補を試さず一つ目の要素を返します();
        var tested = withWhiteSpace ? choice.WithWhiteSpace(spaces) : choice;

        tested.Parse(start).Parsed.Should().Be("abc");
        wasSecondTried().Should().BeFalse();
    }

    /// <summary>後続候補が呼ばれたかを観測できる二候補の選択を作ります。</summary>
    static (OrParser<string> Choice, Func<bool> WasSecondTried) ArrangeFor一つ目の要素のパースに成功したら後続候補を試さず一つ目の要素を返します()
    {
        var secondWasTried = false;
        var choice =
            new OrParser<string>(
                new WordParser("abc"),
                new DebugParser<string>(new WordParser("ab"), () => secondWasTried = true));
        return (choice, () => secondWasTried);
    }

    /// <summary>最初の候補が三文字読めば、選択の終了位置もその三文字の直後になる。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したら一つ目の要素の分だけカーソルが進みます()
    {
        var cursol = tested.Parse(start).Cursol;

        cursol.Index.Should().Be("abc".Length);
    }

    /// <summary>長い単語が一致しなくても、次の短い単語が一致すれば成功する。</summary>
    [Fact]
    public void 一つ目の要素のパースに失敗し二つ目の要素には成功したら成功です()
    {
        tested.Parse(new Cursol("ab")).IsSuccess.Should().BeTrue();
    }

    /// <summary>最初の候補が失敗した場合は、一致した次の候補の単語を返す。</summary>
    [Fact]
    public void 一つ目の要素のパースに失敗し二つ目の要素のパースに成功したら二つ目の要素が返ります()
    {
        tested.Parse(new Cursol("ab")).Parsed.Should().Be("ab");
    }

    /// <summary>二番目の候補だけが一致した場合は、その候補の二文字だけを消費する。</summary>
    [Fact]
    public void 一つ目の要素のパースに失敗し二つ目の要素には成功したら二つ目の要素の分だけカーソルが進みます()
    {
        var cursol = tested.Parse(new Cursol("ab")).Cursol;

        cursol.Index.Should().Be("ab".Length);
    }

    /// <summary>どちらの単語にも一致しない入力は選択全体が失敗する。</summary>
    [Fact]
    public void 二つとも失敗ならパースは失敗です()
    {
        tested.Parse(new Cursol("a")).IsSuccess.Should().BeFalse();
    }

    /// <summary>両方の単語が失敗した結果のカーソルは開始位置にとどまる。</summary>
    [Fact]
    public void 二つとも失敗ならカーソルは進みません()
    {
        var cursol = tested.Parse(new Cursol("a")).Cursol;

        cursol.Index.Should().Be(0);
    }

    /// <summary>先頭が同じ二つの候補から、空白の後に続く文字で一致した候補を選べることを確認します。</summary>
    [Fact]
    public void 選択全体の空白規則を候補の文字間に適用して一致した二文字を返します()
    {
        const string input = "a c";
        var tested = ArrangeFor選択全体の空白規則を候補の文字間に適用して一致した二文字を返します().WithWhiteSpace(spaces);

        var result = tested.Parse(new Cursol(input));

        (result.IsSuccess, result.Cursol.Index).Should().Be((true, input.Length));
        result.Parsed.Should().Be(('a', 'c'));
    }

    /// <summary>兄弟候補の先頭の文字を共用し、後続の文字で選択できるようにします。</summary>
    static OrParser<(char, char)> ArrangeFor選択全体の空白規則を候補の文字間に適用して一致した二文字を返します()
    {
        var first = new CharParser('a');
        return new(
            SequenceParser.Create(first, new CharParser('b')),
            SequenceParser.Create(first, new CharParser('c')));
    }

    /// <summary>候補を差し替えた後の解析では、新しい候補の文字間にも選択の空白規則を適用する。</summary>
    [Fact]
    public void 空白規則を指定した選択でも候補配列の差し替えを反映します()
    {
        var (tested, parsers, first) = ArrangeFor空白規則を指定した選択でも候補配列の差し替えを反映します();

        tested.Parse(new Cursol("a b")).Parsed.Should().Be(('a', 'b'));
        parsers[0] = SequenceParser.Create(first, new CharParser('c'));

        tested.Parse(new Cursol("a c")).Parsed.Should().Be(('a', 'c'));
    }

    /// <summary>後から差し替えられる候補配列を空白付きの選択に渡します。</summary>
    (Parser<(char, char)> Tested, Parser<(char, char)>[] Parsers, CharParser First) ArrangeFor空白規則を指定した選択でも候補配列の差し替えを反映します()
    {
        var first = new CharParser('a');
        Parser<(char, char)>[] parsers = [SequenceParser.Create(first, new CharParser('b'))];
        var tested = new OrParser<(char, char)>(parsers).WithWhiteSpace(spaces);
        return (tested, parsers, first);
    }

    /// <summary>空白規則を指定しても派生選択の独自処理を維持することを確認します。</summary>
    [Fact]
    public void 空白規則を指定しても派生選択の処理と末尾空白を適用します()
    {
        var parser = ArrangeFor空白規則を指定しても派生選択の処理と末尾空白を適用します();
        var tested = parser.WithWhiteSpace(spaces);

        var result = tested.Parse(new Cursol("a "));

        result.Parsed.Should().Be('A');
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>空白設定の前に、大文字へ変換する派生選択パーサーを用意します。</summary>
    static UpperCaseOrParser ArrangeFor空白規則を指定しても派生選択の処理と末尾空白を適用します() => new();

    /// <summary>選択候補の末尾で空白規則を二重に適用しないことを確認します。</summary>
    [Fact]
    public void 選択候補の末尾で空白規則を一度だけ適用します()
    {
        var (tested, calls) = ArrangeFor選択候補の末尾で空白規則を一度だけ適用します();

        var result = tested.Parse(new Cursol("a b"));

        result.IsSuccess.Should().BeTrue();
        calls.Should().Equal(1, 2, 3);
    }

    /// <summary>二文字の候補を作り、空白規則を呼んだ位置を記録します。</summary>
    static (Parser<(char, char)> Tested, List<int> Calls) ArrangeFor選択候補の末尾で空白規則を一度だけ適用します()
    {
        var calls = new List<int>();
        var whiteSpace =
            CallbackCharParser.RecordPositions(
                calls,
                current => current == ' ' ? (true, current, 1) : (false, current, 0));
        var tested =
            new OrParser<(char, char)>(SequenceParser.Create(new CharParser('a'), new CharParser('b')))
                .WithWhiteSpace(whiteSpace);
        return (tested, calls);
    }

    /// <summary>二文字進んで失敗した候補に続き、次の候補を元の文書の同じ位置から試します。</summary>
    [Fact]
    public void 候補が消費して失敗しても次の候補を開始位置から試します()
    {
        var tested = ArrangeFor候補が消費して失敗しても次の候補を開始位置から試します();
        var start = new Cursol("_abc!").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be('a');
        result.Cursol.Should().Be(start.GoFoward(1));
    }

    /// <summary>消費して失敗する候補の後ろに、開始文字に一致する候補を置きます。</summary>
    static OrParser<char> ArrangeFor候補が消費して失敗しても次の候補を開始位置から試します()
        => new(new ConsumingFailureCharParser(), new CharParser('a'));

    /// <summary>すべての候補がそれぞれ入力を消費して失敗しても、選択の呼び出し位置で失敗します。</summary>
    [Fact]
    public void すべての候補が消費して失敗したら元の文書の開始位置を返します()
    {
        var tested = ArrangeForすべての候補が消費して失敗したら元の文書の開始位置を返します();
        var start = new Cursol("_abc!").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(start);
    }

    /// <summary>消費する幅が異なり、それぞれ失敗する二候補を作ります。</summary>
    static OrParser<char> ArrangeForすべての候補が消費して失敗したら元の文書の開始位置を返します()
        => new(
            new CallbackCharParser((current, _) => (false, current, 1)),
            new ConsumingFailureCharParser());

    /// <summary>最初のシーケンスが途中で失敗しても、次のシーケンスを同じ開始位置から照合する。</summary>
    [Fact]
    public void 文字列入力でシーケンスの途中失敗後も次の候補を開始位置から読めます()
    {
        var tested = ArrangeAlternativesWithSameFirstCharacter();
        var start = new Cursol("前あéb").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(('あ', 'é'));
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>文書途中からの両候補がともに途中で失敗すると、元と等しいカーソルで失敗する。</summary>
    [Fact]
    public void 文字列入力で全シーケンスが途中失敗すると元の文書と開始位置を返します()
    {
        var tested = ArrangeAlternativesWithSameFirstCharacter();
        var start = new Cursol("前あいb").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(start);
    }

    /// <summary>構築時に渡した配列の要素を差し替えると、同じ選択パーサーの次回の解析に反映される。</summary>
    [Fact]
    public void 渡した候補配列の差し替えは解析後も文字列入力へ反映されます()
    {
        var (tested, parsers) = ArrangeFor渡した候補配列の差し替えは解析後も文字列入力へ反映されます();

        tested.Parse(new Cursol("a!")).Parsed.Should().Equal('a');
        parsers[0] = new CharParser('あ');

        var result = tested.Parse(new Cursol("あ!"));

        result.Parsed.Should().Equal('あ');
        result.Cursol.Index.Should().Be(1);
    }

    /// <summary>最初の候補を含む配列と、その候補を読む反復パーサーを作ります。</summary>
    static (ZeroOrMoreParser<char> Tested, Parser<char>[] Parsers) ArrangeFor渡した候補配列の差し替えは解析後も文字列入力へ反映されます()
    {
        Parser<char>[] parsers = [new CharParser('a')];
        var tested = new ZeroOrMoreParser<char>(new OrParser<char>(parsers));
        return (tested, parsers);
    }

    /// <summary>反復から呼ばれた派生選択パーサーは基底の候補を照合し、成功した文字を大文字にする。</summary>
    [Fact]
    public void 組み合わせから呼んでも派生選択パーサーの処理と基底実装を使います()
    {
        var (tested, parser) = ArrangeFor組み合わせから呼んでも派生選択パーサーの処理と基底実装を使います();

        var result = tested.Parse(new Cursol("ab!"));

        result.Parsed.Should().Equal('A', 'B');
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(3);
    }

    /// <summary>大文字に変換する派生選択パーサーを反復の子にします。</summary>
    static (ZeroOrMoreParser<char> Tested, UpperCaseOrParser Parser) ArrangeFor組み合わせから呼んでも派生選択パーサーの処理と基底実装を使います()
    {
        var parser = new UpperCaseOrParser();
        var tested = new ZeroOrMoreParser<char>(parser);
        return (tested, parser);
    }

    /// <summary>一文字目は同じで二文字目が異なる候補を用意します。</summary>
    static OrParser<(char, char)> ArrangeAlternativesWithSameFirstCharacter()
        => new(
            SequenceParser.Create(new CharParser('あ'), new CharParser('x')),
            SequenceParser.Create(new CharParser('あ'), new CharParser('é')));
}
