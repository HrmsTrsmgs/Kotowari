using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>3要素を順に照合するシーケンスの成功値と、単語が一致しない場合の失敗を検証する。</summary>
public class 要素を3つ持つSequenceParserのテスト
{
    /// <summary>三要素の中央の子が null で成功した場合も、両隣の文字とともに元の位置順で返す。</summary>
    [Fact]
    public void 間の子がnullで成功しても前後の値とともに保持します()
    {
        var tested = ArrangeFor間の子がnullで成功しても前後の値とともに保持します(middle: null);

        var result = tested.Parse(new Cursol("abc!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(('a', (string?)null, 'c'));
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>三文字を順に照合し、中央の子だけは指定の成功値を返すようにします。</summary>
    /// <param name="middle">中央の子が返す値。</param>
    static SequenceParser<char, string?, char> ArrangeFor間の子がnullで成功しても前後の値とともに保持します(string? middle)
        => SequenceParser.Create(
            new CharParser('a'),
            ParserConverter.Create<string?, char>(new CharParser('b'), _ => middle),
            new CharParser('c'));

    /// <summary>半角スペースを親の後置空白規則に指定した3語のシーケンスを保持します。</summary>
    readonly Parser<(string, string, string)> tested =
        SequenceParser.Create(
            new WordParser("public"),
            new WordParser("static"),
            new WordParser("int"))
            .WithWhiteSpace(new CharParser(' '));


    /// <summary>空白区切りの public static int を三要素として返し、入力末尾を指す。</summary>
    [Fact]
    public void 親に指定した空白規則で三つの単語を読み込み末尾まで進みます()
    {
        var result = tested.Parse(new Cursol("public static int"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(("public", "static", "int"));
        result.Cursol.Index.Should().Be("public static int".Length);
    }

    /// <summary>後置空白を設定しても、派生シーケンスの解析を一度呼び、その成功値と空白を含む終了位置を返す。</summary>
    [Fact]
    public void 空白規則を指定しても派生シーケンスの解析を使います()
    {
        var (parser, whiteSpace) = ArrangeFor空白規則を指定しても派生シーケンスの解析を使います();
        var tested = parser.WithWhiteSpace(whiteSpace);

        var result = tested.Parse(new Cursol("abcd !"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(('X', 'Y', 'Z'));
        result.Cursol.Index.Should().Be(5);
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>独自の成功値と消費文字数を持つ派生シーケンスと空白規則を用意します。</summary>
    static (FixedResultSequenceParser Parser, CharParser WhiteSpace) ArrangeFor空白規則を指定しても派生シーケンスの解析を使います()
        => (new(), new(' '));

    /// <summary>基底の三文字の照合とは異なり、四文字を消費して固定値を返す派生シーケンス。</summary>
    sealed class FixedResultSequenceParser() : SequenceParser<char, char, char>(new CharParser('a'), new CharParser('b'), new CharParser('c'))
    {
        /// <summary>派生型の解析処理が呼び出された回数。</summary>
        public int 呼び出し回数 { get; private set; }

        /// <summary>入力位置を四文字進め、固定値を返す。</summary>
        /// <inheritdoc/>
        protected override bool TryParseCore(Cursol start, out Cursol next, out (char, char, char) parsed)
        {
            呼び出し回数++;
            next = start.GoFoward(4);
            parsed = ('X', 'Y', 'Z');
            return true;
        }
    }

    /// <summary>三語のどこか一語だけが不一致でも、親の空白指定にかかわらず全体が失敗する。</summary>
    /// <param name="入力">一箇所の単語が一致しない入力列。</param>
    [Theory]
    [InlineData("publiac static int")]
    [InlineData("public statiac int")]
    [InlineData("public static innt")]
    public void 親に空白規則を指定してもいずれかの単語が一致しなければ失敗します(string 入力)
    {
        tested.Parse(new Cursol(入力)).IsSuccess.Should().BeFalse();
    }

    /// <summary>三つのうちどの子が消費後に失敗しても開始位置に戻り、その子より先を呼ばない。</summary>
    /// <param name="失敗箇所">失敗を返す子の順番（1始まり）。</param>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void 子が消費して失敗しても開始位置に戻り後続は呼びません(int 失敗箇所)
    {
        var (tested, 呼び出し) = ArrangeFor子が消費して失敗しても開始位置に戻り後続は呼びません(失敗箇所);
        var start = new Cursol("_abc!").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(start);
        呼び出し.Should().Equal(
            from it in Enumerable.Range(1, 失敗箇所)
            select (it, it));
    }

    /// <summary>子が入力を消費した位置と呼び出し順を記録できるシーケンスを用意します。</summary>
    /// <param name="失敗箇所">一から数えた失敗する子の位置。</param>
    static (SequenceParser<char, char, char> Tested, List<(int 順番, int 位置)> Calls) ArrangeFor子が消費して失敗しても開始位置に戻り後続は呼びません(int 失敗箇所)
    {
        var 呼び出し = new List<(int 順番, int 位置)>();
        var 子パーサー = SequenceTestData.FailingChildren(失敗箇所, 呼び出し, step: 1);
        var tested =
            new SequenceParser<char, char, char>(
                子パーサー(1),
                子パーサー(2),
                子パーサー(3));
        return (tested, 呼び出し);
    }

    /// <summary>三つのうちどの子が例外を投げても同じ例外を伝え、それ以降の子を呼ばない。</summary>
    /// <param name="例外箇所">例外を投げる子の順番（1始まり）。</param>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void 子の例外をそのまま伝播し後続は呼びません(int 例外箇所)
    {
        var (tested, exception, 呼び出し) = ArrangeFor子の例外をそのまま伝播し後続は呼びません(例外箇所);

        var parse = () => tested.Parse(new Cursol("abc!"));

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
        呼び出し.Should().Equal(Enumerable.Range(1, 例外箇所));
    }

    /// <summary>指定の子が例外を投げるシーケンスと呼び出し履歴を用意します。</summary>
    /// <param name="例外箇所">一から数えた例外を投げる子の位置。</param>
    static (SequenceParser<char, char, char> Tested, InvalidOperationException Exception, List<int> Calls) ArrangeFor子の例外をそのまま伝播し後続は呼びません(int 例外箇所)
    {
        var exception = new InvalidOperationException();
        var 呼び出し = new List<int>();
        var 子パーサー = SequenceTestData.ThrowingChildren(例外箇所, exception, 呼び出し, step: 1);
        var tested =
            new SequenceParser<char, char, char>(
                子パーサー(1),
                子パーサー(2),
                子パーサー(3));
        return (tested, exception, 呼び出し);
    }

    /// <summary>派生シーケンスと二つの派生文字パーサーを一度ずつ呼び、入れ子の結果と位置を保つ。</summary>
    [Fact]
    public void 子の派生シーケンスと文字パーサーの成功値をそれぞれ使います()
    {
        var (tested, first, second, third) = ArrangeFor子の派生シーケンスと文字パーサーの成功値をそれぞれ使います();

        var result = tested.Parse(new Cursol("_abaa!").GoFoward(1));

        result.Parsed.Should().Be((('A', 'B'), 'A', 'A'));
        result.Cursol.Index.Should().Be(5);
        first.呼び出し回数.Should().Be(1);
        second.呼び出し回数.Should().Be(1);
        third.呼び出し回数.Should().Be(1);
    }

    /// <summary>派生シーケンスと二つの派生文字パーサーを順に組み合わせます。</summary>
    static (SequenceParser<(char, char), char, char> Tested, UpperCaseSequenceParser First, UpperCaseCharParser Second, UpperCaseCharParser Third) ArrangeFor子の派生シーケンスと文字パーサーの成功値をそれぞれ使います()
    {
        var first = new UpperCaseSequenceParser();
        var second = new UpperCaseCharParser();
        var third = new UpperCaseCharParser();
        var tested = new SequenceParser<(char, char), char, char>(first, second, third);
        return (tested, first, second, third);
    }
}
