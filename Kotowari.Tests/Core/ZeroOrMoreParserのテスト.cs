using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>零回以上の反復で返す列、終了位置、派生パーサーや例外の扱いを検証する。</summary>
public class ZeroOrMoreParserのテスト
{
    /// <summary>連続する a を零個以上読み取るパーサー。</summary>
    readonly ZeroOrMoreParser<char> tested;

    /// <summary>既定の子が先頭で一度成功する開始カーソル。</summary>
    readonly Cursol start;

    /// <summary>各テストに共通の設定でパーサーを用意します。</summary>
    public ZeroOrMoreParserのテスト()
    {
        tested = new(new CharParser('a'));
        start = new("a");
    }

    /// <summary>子の成功値が null でも列から落とさず、続く成功値と順に返す。</summary>
    [Fact]
    public void 子のnull成功値を列に保持します()
    {
        var tested = ArrangeFor子のnull成功値を列に保持します(nullFor: 'a');

        var result = tested.Parse(new Cursol("ab!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal(null, "b");
        result.Cursol.Index.Should().Be(2);
    }

    /// <summary>指定文字のときだけ null で成功する子を使う反復を作ります。</summary>
    /// <param name="nullFor">子の成功値を null にする入力文字。</param>
    static ZeroOrMoreParser<string?> ArrangeFor子のnull成功値を列に保持します(char nullFor)
        => new(RepetitionTestData.NullableLetters(nullFor));

    /// <summary>子が位置を進めずに成功すると、反復を打ち切って InvalidOperationException を投げる。</summary>
    [Fact]
    public void 要素が入力を消費せず成功したら例外を投げます()
    {
        var tested = ArrangeFor要素が入力を消費せず成功したら例外を投げます();
        var parse = () => tested.Parse(start);

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>最初に限り無消費で成功する子を使う反復を作ります。</summary>
    static ZeroOrMoreParser<char> ArrangeFor要素が入力を消費せず成功したら例外を投げます()
        => new(CallbackCharParser.SucceedWithoutConsumingOnce('a'));

    /// <summary>長さの異なる文字列から得た列は別入力の解析後も同じ順序を保ち、元の終端位置を指す。</summary>
    /// <param name="length">区切りや停止用の記号を除く要素数。</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(65)]
    [InlineData(257)]
    public void 文字列で列の順序と終端位置を保ち再解析しても結果は変わりません(int length)
    {
        var text = RepetitionTestData.CyclicText(length);
        var tested = ArrangeFor文字列で列の順序と終端位置を保ち再解析しても結果は変わりません();

        var result = tested.Parse(new Cursol(text + "!"));
        tested.Parse(new Cursol(new string('b', length) + "!"));

        result.Parsed.Should().Equal(text);
        result.Cursol.Index.Should().Be(text.Length);
        result.Cursol.Current.Should().Be('!');
        result.Parsed.Should().Equal(text);
    }

    /// <summary>英字とひらがなを値にする文字パーサーを反復の子にします。</summary>
    static ZeroOrMoreParser<char> ArrangeFor文字列で列の順序と終端位置を保ち再解析しても結果は変わりません()
        => new(
            new OrParser<char>(new CharParser('a'), new CharParser('b'), new CharParser('あ')));

    /// <summary>文字列要素の結果を繰り返し列挙しても、後で解析した別の値列は混入しない。</summary>
    [Fact]
    public void 参照型の列も解析後に繰り返し列挙でき別の解析結果と混ざりません()
    {
        var tested = ArrangeFor参照型の列も解析後に繰り返し列挙でき別の解析結果と混ざりません();
        var text = RepetitionTestData.CyclicText(length: 300);

        var result = tested.Parse(new Cursol(text + "!"));
        tested.Parse(new Cursol(new string('z', text.Length) + "!"));

        result.Parsed.Should().Equal(
            from character in text
            select character.ToString());
        result.Parsed.Should().Equal(
            from character in text
            select character.ToString());
    }

    /// <summary>成功値を文字列として蓄える反復を作ります。</summary>
    static ZeroOrMoreParser<string> ArrangeFor参照型の列も解析後に繰り返し列挙でき別の解析結果と混ざりません()
        => new(RepetitionTestData.LettersAsStrings());

    /// <summary>長い反復の途中で投げた例外がそのまま伝わり、再利用時には全要素を読める。</summary>
    [Fact]
    public void 長い列の途中の例外を伝播し同じパーサーで再解析できます()
    {
        var (tested, text, exception, disableException) =
            ArrangeFor長い列の途中の例外を伝播し同じパーサーで再解析できます(length: 100, throwAt: 65);
        Action parse = () => tested.Parse(new Cursol(text + "!"));

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
        disableException();

        tested.Parse(new Cursol(text + "!")).Parsed.Should().Equal(text);
    }

    /// <summary>a を読む途中で例外を投げ、後からその例外を止められる反復を作ります。</summary>
    /// <param name="throwAt">例外を投げる子の開始位置。</param>
    /// <param name="length">例外を解除すれば読み取れる要素数。</param>
    static (ZeroOrMoreParser<char> Tested, string Text, InvalidOperationException Exception, Action DisableException)
        ArrangeFor長い列の途中の例外を伝播し同じパーサーで再解析できます(int length, int throwAt)
    {
        var (child, exception, disableException) = RepetitionTestData.ArrangeThrowingA(throwAt);
        return (new(child), new string('a', length), exception, disableException);
    }

    /// <summary>最初の文字が一致しなくても、零回の反復として成功する。</summary>
    [Fact]
    public void 一つ目の要素のパースに失敗しても成功です()
    {
        tested.Parse(new Cursol("b")).IsSuccess.Should().BeTrue();
    }

    /// <summary>最初の文字が消費なしで失敗すれば、結果の位置は先頭にとどまる。</summary>
    [Fact]
    public void 一つ目の要素のパースに失敗したらカーソルは進みません()
    {
        var cursol = tested.Parse(new Cursol("b")).Cursol;

        cursol.Index.Should().Be(0);
    }

    /// <summary>一度も一致しなければ、反復の成功値は空列になる。</summary>
    [Fact]
    public void 一つ目の要素のパースに失敗したら結果は空です()
    {
        tested.Parse(new Cursol("b")).Parsed.Should().BeEmpty();
    }

    /// <summary>一文字だけが一致する入力でも、反復に成功する。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したら成功です()
    {
        tested.Parse(start).IsSuccess.Should().BeTrue();
    }

    /// <summary>一致した一文字の直後が結果のカーソル位置になる。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したらカーソルは進みます()
    {
        var cursol = tested.Parse(start).Cursol;

        cursol.Index.Should().Be("a".Length);
    }

    /// <summary>一文字の入力で子が一度成功したら、結果列にはその文字だけが入る。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したら一つ目の要素のみが得られます()
    {
        tested.Parse(start).Parsed.Should().Equal('a');
    }

    /// <summary>二文字続けて一致すれば、結果の位置は二文字の直後になる。</summary>
    [Fact]
    public void 二つ目の要素のパースに成功したら二つ分カーソルは進みます()
    {
        var cursol = tested.Parse(new Cursol("aa")).Cursol;

        cursol.Index.Should().Be("aa".Length);
    }

    /// <summary>入力 aa の二回の成功を、結果列の別々の要素として取得できる。</summary>
    [Fact]
    public void 二つ目の要素のパースに成功したら二つ目の要素もパースされます()
    {
        tested.Parse(new Cursol("aa")).Parsed.Should().Equal('a', 'a');
    }

    /// <summary>子の派生型が返す変換済みの文字を保持し、次の試行で失敗時にも進んだ分を消費する。</summary>
    [Fact]
    public void 外部派生パーサーの成功値と失敗時の消費位置を引き継ぎます()
    {
        var (tested, 呼び出し位置) = ArrangeFor外部派生パーサーの成功値と失敗時の消費位置を引き継ぎます();

        var parsed = tested.Parse(new Cursol("a!"));

        parsed.IsSuccess.Should().BeTrue();
        parsed.Parsed.Should().Equal('A');
        parsed.Cursol.Index.Should().Be(2);
        呼び出し位置.Should().Equal(0, 1);
    }

    /// <summary>大文字を返す子を置き、失敗時も子が消費した位置を記録できるようにします。</summary>
    static (ZeroOrMoreParser<char> Tested, List<int> Positions) ArrangeFor外部派生パーサーの成功値と失敗時の消費位置を引き継ぎます()
    {
        var 呼び出し位置 = new List<int>();
        var tested = new ZeroOrMoreParser<char>(CallbackCharParser.RecordPositions(呼び出し位置, current => (current == 'a', 'A', 1)));
        return (tested, 呼び出し位置);
    }

    /// <summary>子の派生型が投げた例外を、反復の終了とみなさず同じ例外として伝える。</summary>
    [Fact]
    public void 外部派生パーサーの例外をそのまま伝播します()
    {
        var (tested, exception) = ArrangeFor外部派生パーサーの例外をそのまま伝播します();

        Action parse = () => tested.Parse(start);

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
    }

    /// <summary>子が毎回同じ例外を投げる反復を作ります。</summary>
    static (ZeroOrMoreParser<char> Tested, InvalidOperationException Exception) ArrangeFor外部派生パーサーの例外をそのまま伝播します()
    {
        var exception = new InvalidOperationException();
        var tested = new ZeroOrMoreParser<char>(new CallbackCharParser((_, _) => throw exception));
        return (tested, exception);
    }

    /// <summary>選択経由でも反復パーサーの上書きを一度呼び、収集した両方の文字が大文字になる。</summary>
    [Fact]
    public void 組み合わせから呼んでも派生反復パーサーの処理と基底実装を使います()
    {
        var (tested, parser) = ArrangeFor組み合わせから呼んでも派生反復パーサーの処理と基底実装を使います();

        var result = tested.Parse(new Cursol("aa!"));

        result.Parsed.Should().Equal('A', 'A');
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>大文字に変換する派生反復パーサーを選択の子にします。</summary>
    static (OrParser<IEnumerable<char>> Tested, UpperCaseZeroOrMoreParser Parser) ArrangeFor組み合わせから呼んでも派生反復パーサーの処理と基底実装を使います()
    {
        var parser = new UpperCaseZeroOrMoreParser();
        var tested = new OrParser<IEnumerable<char>>(parser);
        return (tested, parser);
    }

    /// <summary>シーケンス末尾でも派生反復パーサーの処理を保持します。</summary>
    [Fact]
    public void シーケンス末尾の親空白設定でも派生反復パーサーの処理を使います()
    {
        var (sequence, parser) = ArrangeForシーケンス末尾の親空白設定でも派生反復パーサーの処理を使います();
        var tested = sequence.WithWhiteSpace(new CharParser(' '));

        var result = tested.Parse(new Cursol("! aa"));

        result.Parsed.Item2.Should().Equal('A', 'A');
        result.Cursol.Index.Should().Be(4);
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>大文字化する派生反復パーサーをシーケンスの末尾に置きます。</summary>
    static (SequenceParser<char, IEnumerable<char>> Sequence, UpperCaseZeroOrMoreParser Parser) ArrangeForシーケンス末尾の親空白設定でも派生反復パーサーの処理を使います()
    {
        var parser = new UpperCaseZeroOrMoreParser();
        return (new(new CharParser('!'), parser), parser);
    }
}
