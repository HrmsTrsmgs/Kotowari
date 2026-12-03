using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>区切り付き反復の値列、区切りを確定する位置、無進捗や例外での終了を検証する。</summary>
public class DelimitedSequenceParserのテスト
{
    /// <summary>コンマで区切った a の列を読むパーサー。</summary>
    readonly DelimitedSequenceParser<char, char> tested;

    /// <summary>既定の子が先頭で一度成功する開始カーソル。</summary>
    readonly Cursol start;

    /// <summary>各テストに共通の設定でパーサーを用意します。</summary>
    public DelimitedSequenceParserのテスト()
    {
        tested = new(new CharParser('a'), new CharParser(','));
        start = new("a");
    }

    /// <summary>区切りと要素が null を返しても成功として消費し、結果列には要素の値だけが順に残る。</summary>
    [Fact]
    public void 要素と区切りのnull成功値を失敗と区別します()
    {
        var tested = ArrangeFor要素と区切りのnull成功値を失敗と区別します(nullFor: 'a');

        var result = tested.Parse(new Cursol("a,b!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal(null, "b");
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>指定文字と区切りを null の成功値にする区切り付き反復を作ります。</summary>
    /// <param name="nullFor">子の成功値を null にする入力文字。</param>
    static DelimitedSequenceParser<string?, string?> ArrangeFor要素と区切りのnull成功値を失敗と区別します(char nullFor)
        => new(
            RepetitionTestData.NullableLetters(nullFor),
            ParserConverter.Create<string?, char>(new CharParser(','), _ => null));

    /// <summary>要素と区切りの両方が成功しても一巡で位置が変わらなければ InvalidOperationException を投げる。</summary>
    [Fact]
    public void 要素と区切りの一巡で入力を消費せず成功したら例外を投げます()
    {
        var tested = ArrangeFor要素と区切りの一巡で入力を消費せず成功したら例外を投げます();
        var parse = () => tested.Parse(start);

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>要素と区切りがともに無消費で成功する反復を作ります。</summary>
    static DelimitedSequenceParser<char, char> ArrangeFor要素と区切りの一巡で入力を消費せず成功したら例外を投げます()
        => new(
            new CallbackCharParser((_, _) => (true, 'a', 0)),
            CallbackCharParser.SucceedWithoutConsumingOnce(','));

    /// <summary>要素が位置を変えなくてもコンマが進めば、その両側の要素を結果に含める。</summary>
    [Fact]
    public void 要素が空でも区切りが入力を消費すれば反復を続けます()
    {
        var tested = ArrangeFor要素が空でも区切りが入力を消費すれば反復を続けます();

        var result = tested.Parse(new Cursol(",!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'a');
        result.Cursol.Index.Should().Be(1);
    }

    /// <summary>要素だけが無消費で成功する反復を作ります。</summary>
    static DelimitedSequenceParser<char, char> ArrangeFor要素が空でも区切りが入力を消費すれば反復を続けます()
        => new(
            new CallbackCharParser((_, _) => (true, 'a', 0)),
            new CharParser(','));

    /// <summary>区切りが位置を変えなくても各要素が一文字ずつ消費すれば、二つの要素を取得できる。</summary>
    [Fact]
    public void 区切りが空でも要素が入力を消費すれば反復を続けます()
    {
        var tested = ArrangeFor区切りが空でも要素が入力を消費すれば反復を続けます();

        var result = tested.Parse(new Cursol("aa!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'a');
        result.Cursol.Index.Should().Be(2);
    }

    /// <summary>区切りだけが無消費で成功する反復を作ります。</summary>
    static DelimitedSequenceParser<char, char> ArrangeFor区切りが空でも要素が入力を消費すれば反復を続けます()
        => new(
            new CharParser('a'),
            new CallbackCharParser((_, _) => (true, ',', 0)));

    /// <summary>空列から長い列まで、別入力の解析後にも元の文字列要素を同じ順に列挙でき、余分なコンマは残る。</summary>
    /// <param name="length">区切りや停止用の記号を除く要素数。</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(17)]
    [InlineData(65)]
    public void 参照型の列の順序と終端位置を保ち再解析後も繰り返し列挙できます(int length)
    {
        var (tested, text, values) = ArrangeFor参照型の列の順序と終端位置を保ち再解析後も繰り返し列挙できます(length);

        var result = tested.Parse(new Cursol(text + ",!"));
        result.Parsed.Should().Equal(values);
        tested.Parse(new Cursol("z,z!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal(values);
        result.Cursol.Index.Should().Be(text.Length);
        result.Cursol.Current.Should().Be(',');
    }

    /// <summary>既知の要素列をコンマで区切った入力と、文字列値を集める反復を用意します。</summary>
    /// <param name="length">区切りを除いた要素数。</param>
    static (DelimitedSequenceParser<string, char> Tested, string Text, IEnumerable<string> Values)
        ArrangeFor参照型の列の順序と終端位置を保ち再解析後も繰り返し列挙できます(int length)
    {
        var values =
            from character in RepetitionTestData.CyclicText(length)
            select character.ToString();
        var text = string.Join(",", values);
        return (new(RepetitionTestData.LettersAsStrings(), new CharParser(',')), text, values);
    }

    /// <summary>区切りか次の要素が失敗時にカーソルを進めても、確定した最後の要素の直後までしか消費しない。</summary>
    /// <param name="input">解析に渡す入力文字列。</param>
    [Theory]
    [InlineData("a,!")]
    [InlineData("a!")]
    public void 要素や区切り子が消費して失敗しても最後の要素の直後を返します(string input)
    {
        var tested = ArrangeFor要素や区切り子が消費して失敗しても最後の要素の直後を返します();

        var result = tested.Parse(new Cursol(input));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('A');
        result.Cursol.Index.Should().Be(1);
    }

    /// <summary>要素と区切りが失敗時にも一文字消費する反復を作ります。</summary>
    static DelimitedSequenceParser<char, char> ArrangeFor要素や区切り子が消費して失敗しても最後の要素の直後を返します()
        => new(
            new CallbackCharParser((current, _) => (current == 'a', 'A', 1)),
            new CallbackCharParser((current, _) => (current == ',', current, 1)));

    /// <summary>長い区切り列で投げられた例外がそのまま届き、その後も同じパーサーで全要素を読める。</summary>
    [Fact]
    public void 長い列の途中の例外を伝播し同じパーサーで再解析できます()
    {
        var (tested, text, exception, disableException) =
            ArrangeFor長い列の途中の例外を伝播し同じパーサーで再解析できます(length: 65, throwAt: 128);
        var parse = () => tested.Parse(new Cursol(text + "!"));

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
        disableException();

        tested.Parse(new Cursol(text + "!")).Parsed.Should().Equal(Enumerable.Repeat('a', 65));
    }

    /// <summary>a を読む途中で例外を投げ、後からその例外を止められる反復を作ります。</summary>
    /// <param name="throwAt">例外を投げる子の開始位置。</param>
    /// <param name="length">例外を解除すれば読み取れる要素数。</param>
    static (DelimitedSequenceParser<char, char> Tested, string Text, InvalidOperationException Exception, Action DisableException)
        ArrangeFor長い列の途中の例外を伝播し同じパーサーで再解析できます(int length, int throwAt)
    {
        var (child, exception, disableException) = RepetitionTestData.ArrangeThrowingA(throwAt);
        var text = string.Join(",", Enumerable.Repeat("a", length));
        return (new(child, new CharParser(',')), text, exception, disableException);
    }

    /// <summary>最初の文字が要素に一致しなくても、区切り列の解析自体は成功する。</summary>
    [Fact]
    public void 最初の要素のパースに失敗しても成功です()
    {
        tested.Parse(new Cursol("b")).IsSuccess.Should().BeTrue();
    }

    /// <summary>最初の要素が一致しない場合は、結果のカーソルが入力の先頭を指す。</summary>
    [Fact]
    public void 最初の要素のパースに失敗すればカーソルは進みません()
    {
        var cursol = tested.Parse(new Cursol("b")).Cursol;

        cursol.Index.Should().Be(0);
    }

    /// <summary>最初の要素が一致しない場合の解析値は空列である。</summary>
    [Fact]
    public void 最初の要素のパースに失敗すれば空の要素が結果となります()
    {
        tested.Parse(new Cursol("b")).Parsed.Should().BeEmpty();
    }

    /// <summary>区切りのない要素一つの入力でも解析に成功する。</summary>
    [Fact]
    public void 最初の要素のパースに成功すれば成功です()
    {
        tested.Parse(start).IsSuccess.Should().BeTrue();
    }

    /// <summary>要素が一つのときはその一文字の直後が終了位置となる。</summary>
    [Fact]
    public void 最初の要素のパースに成功すればカーソルが進みます()
    {
        var cursol = tested.Parse(start).Cursol;

        cursol.Index.Should().Be("a".Length);
    }
    /// <summary>区切りのない入力からは最初の要素だけを返す。</summary>
    [Fact]
    public void 最初の要素のパースに成功すれば最初の一つが結果になります()
    {
        tested.Parse(start).Parsed.Should().Equal('a');
    }
    /// <summary>次の要素のない末尾のコンマは確定せず、その手前を返す。</summary>
    [Fact]
    public void 区切り子で終わった場合は区切り子は読み込みません()
    {
        var cursol = tested.Parse(new Cursol("a,")).Cursol;

        cursol.Index.Should().Be("a".Length);
    }

    /// <summary>コンマでつないだ二つの要素を、コンマを含めず順に返す。</summary>
    [Fact]
    public void 二つ目の要素も結果に入ります()
    {
        tested.Parse(new Cursol("a,a")).Parsed.Should().Equal('a', 'a');
    }
}
