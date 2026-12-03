using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>一回以上の反復が成立する条件、結果の順序と寿命、および反復の終了位置を検証する。</summary>
public class OneOrMoreParserのテスト
{
    /// <summary>連続する a を一つ以上読み取るパーサー。</summary>
    readonly OneOrMoreParser<char> tested;

    /// <summary>既定の子が先頭で一度成功する開始カーソル。</summary>
    readonly Cursol start;

    /// <summary>各テストに共通の設定でパーサーを用意します。</summary>
    public OneOrMoreParserのテスト()
    {
        tested = new(new CharParser('a'));
        start = new("a");
    }

    /// <summary>子の成功値が null でも一要素として保持し、続く文字列と順に返す。</summary>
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
    static OneOrMoreParser<string?> ArrangeFor子のnull成功値を列に保持します(char nullFor)
        => new(RepetitionTestData.NullableLetters(nullFor));

    /// <summary>最初の子が位置を進めず成功すれば、再試行せず InvalidOperationException を投げる。</summary>
    [Fact]
    public void 最初の要素が入力を消費せず成功したら例外を投げます()
    {
        var tested = ArrangeFor最初の要素が入力を消費せず成功したら例外を投げます();
        var parse = () => tested.Parse(start);

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>最初に限り無消費で成功する子を使う反復を作ります。</summary>
    static OneOrMoreParser<char> ArrangeFor最初の要素が入力を消費せず成功したら例外を投げます()
        => new(CallbackCharParser.SucceedWithoutConsumingOnce('a'));

    /// <summary>異なる長さの文字列要素を読んだ後に別入力を解析しても、元の値列と終了位置を維持する。</summary>
    /// <param name="length">区切りや停止用の記号を除く要素数。</param>
    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(17)]
    [InlineData(65)]
    public void 参照型の列の順序と終端位置を保ち再解析後も繰り返し列挙できます(int length)
    {
        var text = RepetitionTestData.CyclicText(length);
        var tested = ArrangeFor参照型の列の順序と終端位置を保ち再解析後も繰り返し列挙できます();

        var result = tested.Parse(new Cursol(text + "!"));
        result.Parsed.Should().Equal(
            from character in text
            select character.ToString());
        tested.Parse(new Cursol(new string('z', length) + "!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal(
            from character in text
            select character.ToString());
        result.Cursol.Index.Should().Be(text.Length);
        result.Cursol.Current.Should().Be('!');
    }

    /// <summary>成功値を文字列として蓄える反復を作ります。</summary>
    static OneOrMoreParser<string> ArrangeFor参照型の列の順序と終端位置を保ち再解析後も繰り返し列挙できます()
        => new(RepetitionTestData.LettersAsStrings());

    /// <summary>最初の子が一文字進んで失敗しても、反復は失敗し、開始カーソルを返す。</summary>
    [Fact]
    public void 最初の要素が消費して失敗しても開始位置を返します()
    {
        var (tested, 呼び出し位置) = ArrangeFor最初の要素が消費して失敗しても開始位置を返します();
        var start = new Cursol("a!b").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(start);
        呼び出し位置.Should().Equal(1);
    }

    /// <summary>常に一文字消費して失敗する子の開始位置を記録します。</summary>
    static (OneOrMoreParser<char> Tested, List<int> Positions) ArrangeFor最初の要素が消費して失敗しても開始位置を返します()
    {
        var 呼び出し位置 = new List<int>();
        var tested = new OneOrMoreParser<char>(CallbackCharParser.RecordPositions(呼び出し位置, current => (false, current, 1)));
        return (tested, 呼び出し位置);
    }

    /// <summary>成功の後で子が進んで失敗した場合、その終了位置を返し、結果の再列挙では子を再実行しない。</summary>
    [Fact]
    public void 後続の要素が消費して失敗した位置を引き継ぎ列挙では子を呼びません()
    {
        var (tested, 呼び出し位置) = ArrangeFor後続の要素が消費して失敗した位置を引き継ぎ列挙では子を呼びません();

        var result = tested.Parse(new Cursol("aa!b"));

        呼び出し位置.Should().Equal(0, 1, 2);
        result.IsSuccess.Should().BeTrue();
        result.Cursol.Index.Should().Be(3);
        result.Parsed.Should().Equal('A', 'A');
        result.Parsed.Should().Equal('A', 'A');
        呼び出し位置.Should().Equal(0, 1, 2);
    }

    /// <summary>読み取った a を大文字に変え、失敗時も一文字消費する子の開始位置を記録します。</summary>
    static (OneOrMoreParser<char> Tested, List<int> Positions) ArrangeFor後続の要素が消費して失敗した位置を引き継ぎ列挙では子を呼びません()
    {
        var 呼び出し位置 = new List<int>();
        var tested = new OneOrMoreParser<char>(CallbackCharParser.RecordPositions(呼び出し位置, current => (current == 'a', 'A', 1)));
        return (tested, 呼び出し位置);
    }

    /// <summary>長い反復の途中で子が投げた例外は置き換えず、その後も同じパーサーを再利用できる。</summary>
    [Fact]
    public void 長い列の途中の例外を伝播し同じパーサーで再解析できます()
    {
        var (tested, text, exception, disableException) =
            ArrangeFor長い列の途中の例外を伝播し同じパーサーで再解析できます(length: 65, throwAt: 64);
        var parse = () => tested.Parse(new Cursol(text + "!"));

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
        disableException();

        tested.Parse(new Cursol(text + "!")).Parsed.Should().Equal(text);
    }

    /// <summary>a を読む途中で例外を投げ、後からその例外を止められる反復を作ります。</summary>
    /// <param name="throwAt">例外を投げる子の開始位置。</param>
    /// <param name="length">例外を解除すれば読み取れる要素数。</param>
    static (OneOrMoreParser<char> Tested, string Text, InvalidOperationException Exception, Action DisableException)
        ArrangeFor長い列の途中の例外を伝播し同じパーサーで再解析できます(int length, int throwAt)
    {
        var (child, exception, disableException) = RepetitionTestData.ArrangeThrowingA(throwAt);
        return (new(child), new string('a', length), exception, disableException);
    }

    /// <summary>最初の文字が一致しなければ、一つ以上という下限を満たさず失敗する。</summary>
    [Fact]
    public void 一つ目の要素のパースに失敗したら失敗です()
    {
        tested.Parse(new Cursol("b")).IsSuccess.Should().BeFalse();
    }

    /// <summary>入力が一致する一文字だけなら、一つ以上の反復に成功する。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したら成功です()
    {
        tested.Parse(start).IsSuccess.Should().BeTrue();
    }

    /// <summary>入力の a 一文字に対し、値 a だけを含む一要素の列を返す。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したら一つ目の要素のみが得られます()
    {
        tested.Parse(start).Parsed.Should().Equal('a');
    }

    /// <summary>一文字だけが一致した入力では、結果の位置はその文字の直後になる。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したらカーソルは進みます()
    {
        var cursol = tested.Parse(start).Cursol;

        cursol.Index.Should().Be("a".Length);
    }

    /// <summary>二文字続けて一致した場合は、両方を消費した位置を返す。</summary>
    [Fact]
    public void 二つ目の要素のパースに成功したら二つ分カーソルは進みます()
    {
        var cursol = tested.Parse(new Cursol("aa")).Cursol;

        cursol.Index.Should().Be("aa".Length);
    }

    /// <summary>二回の成功を二つの要素として入力順に返す。</summary>
    [Fact]
    public void 二つ目の要素のパースに成功したら二つ目の要素もパースされます()
    {
        tested.Parse(new Cursol("aa")).Parsed.Should().Equal('a', 'a');
    }

    /// <summary>反復に指定した空白規則で文字間の空白を読み飛ばし、二つの文字と入力の末尾位置を返すことを確認します。</summary>
    [Fact]
    public void 反復の空白規則を要素間に適用して二つの文字を返します()
    {
        var withWhiteSpace = tested.WithWhiteSpace(new CharParser(' '));

        var result = withWhiteSpace.Parse(new Cursol("a a"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'a');
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>一文字の成功後に不一致となっても、一つ以上という条件は満たす。</summary>
    [Fact]
    public void 二つ目の要素のパースに失敗しても全体としては成功です()
    {
        tested.Parse(new Cursol("ab")).IsSuccess.Should().BeTrue();
    }

    /// <summary>二文字目が消費なしで失敗したら、一文字目の直後にとどまる。</summary>
    [Fact]
    public void 二つ目の要素のパースに失敗したら一つ分カーソルは進みます()
    {
        var cursol = tested.Parse(new Cursol("ab")).Cursol;

        cursol.Index.Should().Be("a".Length);
    }

    /// <summary>二文字目が一致しない場合、結果列には最初の文字だけが残る。</summary>
    [Fact]
    public void 二つ目の要素のパースに失敗したらパース結果は一文字分です()
    {
        tested.Parse(new Cursol("ab")).Parsed.Should().Equal('a');
    }

    /// <summary>空白付きの入口でも、派生型の解析を一度呼んで、その終了位置から空白を読み飛ばします。</summary>
    [Fact]
    public void 空白規則を指定しても派生パーサーの結果と後置空白を適用します()
    {
        var (parser, whiteSpace) = ArrangeFor空白規則を指定しても派生パーサーの結果と後置空白を適用します();
        var tested = parser.WithWhiteSpace(whiteSpace);
        var start = new Cursol("aa_!");

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('X', 'Y');
        result.Cursol.Should().Be(start.GoFoward(3));
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>独自の解析結果を返す派生パーサーと下線の空白規則を用意します。</summary>
    static (FixedValuesOneOrMoreParser Parser, CharParser WhiteSpace) ArrangeFor空白規則を指定しても派生パーサーの結果と後置空白を適用します()
        => (new(), new('_'));

    /// <summary>二文字を消費し、基底の反復では得られない値を返す派生パーサーです。</summary>
    sealed class FixedValuesOneOrMoreParser() : OneOrMoreParser<char>(new CharParser('a'))
    {
        /// <summary>派生型の解析処理に到達した回数。</summary>
        internal int 呼び出し回数 { get; private set; }

        /// <summary>派生型が呼ばれたことを、結果の値と呼び出し回数から確認できるようにします。</summary>
        /// <inheritdoc/>
        protected override bool TryParseCore(Cursol start, out Cursol next, out IEnumerable<char> parsed)
        {
            呼び出し回数++;
            next = start.GoFoward(2);
            parsed = ['X', 'Y'];
            return true;
        }
    }
}
