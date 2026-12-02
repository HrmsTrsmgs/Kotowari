using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>選択候補の試行順、最初の成功値、候補間の巻き戻しと派生型への委譲を検証する。</summary>
public class OrParserのテスト
{
    /// <summary>先頭の候補 abc を、短い候補 ab より優先する選択。</summary>
    readonly OrParser<string> tested;

    /// <summary>各テストに共通の設定でパーサーを用意します。</summary>
    public OrParserのテスト() => tested = new(new WordParser("abc"), new WordParser("ab"));

    /// <summary>最初の候補が null を返して成功したら、後続の代替値ではなく null を保持する。</summary>
    [Fact]
    public void 一つ目の要素がnullで成功したら失敗と区別してその値を返します()
    {
        var tested =
            new OrParser<string?>(
                ParserConverter.Create<string?, string>(new WordParser("abc"), _ => null),
                ParserConverter.Create<string?, string>(new WordParser("abc"), _ => "fallback"));

        var result = tested.Parse(new Cursol("abc!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeNull();
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>先頭の候補が入力に一致した時点で選択全体は成功する。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したら成功です()
    {
        tested.Parse(new Cursol("abc")).IsSuccess.Should().BeTrue();
    }

    /// <summary>先頭の単語が一致したら、空白規則の有無にかかわらず短い後続候補は試さず、最初の単語を返す。</summary>
    /// <param name="withWhiteSpace">選択に空白規則を指定する場合は true。</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 一つ目の要素のパースに成功したら後続候補を試さず一つ目の要素を返します(bool withWhiteSpace)
    {
        var secondWasTried = false;
        var choice =
            new OrParser<string>(
                new WordParser("abc"),
                new DebugParser<string>(new WordParser("ab"), () => secondWasTried = true));
        var tested = withWhiteSpace ? choice.WithWhiteSpace(new CharParser(' ')) : choice;

        tested.Parse(new Cursol("abc")).Parsed.Should().Be("abc");
        secondWasTried.Should().BeFalse();
    }

    /// <summary>最初の候補が三文字読めば、選択の終了位置もその三文字の直後になる。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したら一つ目の要素の分だけカーソルが進みます()
    {
        var cursol = tested.Parse(new Cursol("abc")).Cursol;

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
        var a = new CharParser('a');
        var tested =
            new OrParser<(char, char)>(
                SequenceParser.Create(a, new CharParser('b')),
                SequenceParser.Create(a, new CharParser('c')))
                .WithWhiteSpace(new CharParser(' '));

        var result = tested.Parse(new Cursol(input));

        (result.IsSuccess, result.Cursol.Index).Should().Be((true, input.Length));
        result.Parsed.Should().Be(('a', 'c'));
    }

    /// <summary>候補を差し替えた後の解析では、新しい候補の文字間にも選択の空白規則を適用する。</summary>
    [Fact]
    public void 空白規則を指定した選択でも候補配列の差し替えを反映します()
    {
        var first = new CharParser('a');
        Parser<(char, char)>[] parsers = [SequenceParser.Create(first, new CharParser('b'))];
        var tested = new OrParser<(char, char)>(parsers).WithWhiteSpace(new CharParser(' '));

        tested.Parse(new Cursol("a b")).Parsed.Should().Be(('a', 'b'));
        parsers[0] = SequenceParser.Create(first, new CharParser('c'));

        tested.Parse(new Cursol("a c")).Parsed.Should().Be(('a', 'c'));
    }

    /// <summary>空白規則を指定しても派生選択の独自処理を維持することを確認します。</summary>
    [Fact]
    public void 空白規則を指定しても派生選択の処理と末尾空白を適用します()
    {
        var parser = new UpperCaseOrParser();
        var tested = parser.WithWhiteSpace(new CharParser(' '));

        var result = tested.Parse(new Cursol("a "));

        result.Parsed.Should().Be('A');
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>選択候補の末尾で空白規則を二重に適用しないことを確認します。</summary>
    [Fact]
    public void 選択候補の末尾で空白規則を一度だけ適用します()
    {
        var calls = new List<int>();
        var whiteSpace =
            CallbackCharParser.RecordPositions(
                calls,
                current => current == ' ' ? (true, current, 1) : (false, current, 0));
        var tested =
            new OrParser<(char, char)>(SequenceParser.Create(new CharParser('a'), new CharParser('b')))
                .WithWhiteSpace(whiteSpace);

        var result = tested.Parse(new Cursol("a b"));

        result.IsSuccess.Should().BeTrue();
        calls.Should().Equal(1, 2, 3);
    }

    /// <summary>二文字進んで失敗した候補に続き、次の候補を元の文書の同じ位置から試します。</summary>
    [Fact]
    public void 候補が消費して失敗しても次の候補を開始位置から試します()
    {
        var tested = new OrParser<char>(new ConsumingFailureCharParser(), new CharParser('a'));
        var start = new Cursol("_abc!").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be('a');
        result.Cursol.Should().Be(start.GoFoward(1));
    }

    /// <summary>すべての候補がそれぞれ入力を消費して失敗しても、選択の呼び出し位置で失敗します。</summary>
    [Fact]
    public void すべての候補が消費して失敗したら元の文書の開始位置を返します()
    {
        var tested =
            new OrParser<char>(
                new CallbackCharParser((current, _) => (false, current, 1)),
                new ConsumingFailureCharParser());
        var start = new Cursol("_abc!").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(start);
    }

    /// <summary>最初のシーケンスが途中で失敗しても、次のシーケンスを同じ開始位置から照合する。</summary>
    [Fact]
    public void 文字列入力でシーケンスの途中失敗後も次の候補を開始位置から読めます()
    {
        var tested =
            new OrParser<(char, char)>(
                SequenceParser.Create(new CharParser('あ'), new CharParser('x')),
                SequenceParser.Create(new CharParser('あ'), new CharParser('é')));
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
        var tested =
            new OrParser<(char, char)>(
                SequenceParser.Create(new CharParser('あ'), new CharParser('x')),
                SequenceParser.Create(new CharParser('あ'), new CharParser('é')));
        var start = new Cursol("前あいb").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(start);
    }

    /// <summary>構築時に渡した配列の要素を差し替えると、同じ選択パーサーの次回の解析に反映される。</summary>
    [Fact]
    public void 渡した候補配列の差し替えは解析後も文字列入力へ反映されます()
    {
        Parser<char>[] parsers = [new CharParser('a')];
        var tested = new ZeroOrMoreParser<char>(new OrParser<char>(parsers));

        tested.Parse(new Cursol("a!")).Parsed.Should().Equal('a');
        parsers[0] = new CharParser('あ');

        var result = tested.Parse(new Cursol("あ!"));

        result.Parsed.Should().Equal('あ');
        result.Cursol.Index.Should().Be(1);
    }

    /// <summary>反復から呼ばれた派生選択パーサーは基底の候補を照合し、成功した文字を大文字にする。</summary>
    [Fact]
    public void 組み合わせから呼んでも派生選択パーサーの処理と基底実装を使います()
    {
        var parser = new UpperCaseOrParser();
        var tested = new ZeroOrMoreParser<char>(parser);

        var result = tested.Parse(new Cursol("ab!"));

        result.Parsed.Should().Equal('A', 'B');
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(3);
    }
}
