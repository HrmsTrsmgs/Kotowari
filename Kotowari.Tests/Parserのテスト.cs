using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Marimo.Kotowari.Tests.Core;
using System.Globalization;
using Xunit;

namespace Marimo.Kotowari.Tests;

/// <summary>基底パーサーを介した子の解析、後置空白の読み飛ばしと規則の継承を検証する。</summary>
public class Parserのテスト
{
    /// <summary>空白を設定する前の既定の単語パーサー。</summary>
    readonly WordParser publicWord = new("public");

    /// <summary>後置空白の確認で一文字を読む既定の子。</summary>
    readonly CharParser hiraganaA = new('あ');

    /// <summary>一文字の下線を読む空白規則。</summary>
    readonly CharParser underscores = new('_');

    /// <summary>一文字のハイフンを読む空白規則。</summary>
    readonly CharParser hyphens = new('-');

    /// <summary>一文字の半角スペースを読む空白規則。</summary>
    readonly CharParser spaces = new(' ');

    /// <summary>派生パーサーは子が読んだ単語を文字数に変換し、子の終了位置を返せる。</summary>
    [Fact]
    public void 派生パーサーは異なる結果型の子を解析して値と消費位置を返せます()
    {
        Parser<int> tested = ArrangeFor派生パーサーは異なる結果型の子を解析して値と消費位置を返せます();
        var start = new Cursol("abc!");

        ParseResult<int> result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(3);
        result.Cursol.Should().Be(start.GoFoward(3));
    }

    /// <summary>子が読んだ単語を文字数へ変換する派生パーサーを作ります。</summary>
    static Parser<int> ArrangeFor派生パーサーは異なる結果型の子を解析して値と消費位置を返せます()
        => new ConvertingChildParser<string, int>(new WordParser("abc"), it => it.Length);

    /// <summary>子が null で成功すると、派生パーサーからも null と子の終了位置を取得できます。</summary>
    [Fact]
    public void 派生パーサーは子のnull成功値と終了位置を返せます()
    {
        var tested = ArrangeNullChildForwarder();
        var start = new Cursol("a!");

        ParseResult<string?> result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeNull();
        result.Cursol.Should().Be(start.GoFoward(1));
    }

    /// <summary>子が消費して失敗すると、その位置で失敗し、成功値にはアクセスできません。</summary>
    [Fact]
    public void 派生パーサーは子が消費した位置で失敗し値を返しません()
    {
        var tested = ArrangeNullChildForwarder();
        var start = new Cursol("b!");

        ParseResult<string?> result = tested.Parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(start.GoFoward(1));
        var readParsed = () => result.Parsed;
        readParsed.Should().Throw<InvalidOperationException>();
    }

    /// <summary>子と空白規則がともに null を返しても、子の成功値と最後の空白の直後の位置を保つ。</summary>
    [Fact]
    public void 子と後置空白がnullで成功しても子の値と空白の消費を保ちます()
    {
        var tested = ArrangeFor子と後置空白がnullで成功しても子の値と空白の消費を保ちます(childValue: null, spaceValue: null);

        var result = tested.Parse(new Cursol("a__!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeNull();
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>一文字を消費する子と後置空白に指定した成功値を返させます。</summary>
    /// <param name="childValue">子が成功時に返す値。</param>
    /// <param name="spaceValue">後置空白が成功時に返す値。</param>
    static Parser<string?> ArrangeFor子と後置空白がnullで成功しても子の値と空白の消費を保ちます(string? childValue, string? spaceValue)
        => ParserConverter.Create<string?, char>(new CharParser('a'), _ => childValue)
                .WithWhiteSpace(ParserConverter.Create<string?, char>(new CharParser('_'), _ => spaceValue));

    /// <summary>親シーケンスに指定した下線を各単語の後で読み飛ばし、次の記号を残す。</summary>
    [Fact]
    public void 親に指定した空白規則を未指定の子が引き継ぎます()
    {
        var tested = ArrangeTwoWordSequence(publicWord).WithWhiteSpace(underscores);

        var result = tested.Parse(new Cursol("public__static_!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(("public", "static"));
        result.Cursol.Index.Should().Be(15);
        result.Cursol.Current.Should().Be('!');
    }

    /// <summary>引用符の内側は本文として読み、閉じ引用符の後にある空白だけを読み飛ばします。</summary>
    [Fact]
    public void Rawは引用符内の空白を本文に残し閉じ引用符の後の空白を消費します()
    {
        const string input = "\"  a b  \"  ";
        var quoted = ArrangeQuotedSequence('"');
        var tested = ArrangeForRawは引用符内の空白を本文に残し閉じ引用符の後の空白を消費します(
            quoted.Raw().WithWhiteSpace(spaces));

        var result = tested.Parse(new Cursol(input));

        result.IsSuccess.Should().BeTrue();
        result.Cursol.Index.Should().Be(input.Length);
        result.Parsed.Should().Be("  a b  ");
    }

    /// <summary>引用符付きの結果から引用符を除き、本文を連結します。</summary>
    /// <param name="quoted">本文と前後の引用符を分けて返す規則。</param>
    static Parser<string> ArrangeForRawは引用符内の空白を本文に残し閉じ引用符の後の空白を消費します(
        Parser<(char, IEnumerable<char>, char)> quoted)
        => ParserConverter.Create(quoted, it => new string([.. it.Item2]));

    /// <summary>数字列内部には空白規則を適用せず、後置空白の次の数字を残します。</summary>
    [Fact]
    public void Rawを指定した数字列は空白の手前の数字を返して次の数字を残します()
    {
        var digits = ArrangeForRawを指定した数字列は空白の手前の数字を返して次の数字を残します();
        var tested = digits.Raw().WithWhiteSpace(spaces);

        var result = tested.Parse(new Cursol("1 2"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('1');
        result.Cursol.Index.Should().Be(2);
        result.Cursol.Current.Should().Be('2');
    }

    /// <summary>入力の数字が続く限り一文字ずつ読みます。</summary>
    static OneOrMoreParser<char> ArrangeForRawを指定した数字列は空白の手前の数字を返して次の数字を残します()
        => new(new ConditionalCharParser(char.IsDigit));

    /// <summary>反復する加算項でも演算子の前後にある空白を読み飛ばせることを、合計と終了位置で確認します。</summary>
    [Fact]
    public void 加算式全体に指定した空白規則で項を末尾まで読み取り合計を返します()
    {
        const string input = "2 + 3";
        var tested = ArrangeAdditionParser().WithWhiteSpace(spaces);

        var result = tested.Parse(new Cursol(input));

        result.IsSuccess.Should().BeTrue();
        (result.Parsed, result.Cursol.Index).Should().Be((5, input.Length));
    }

    /// <summary>埋め込みの計算と引用文字列の連結で空白を読み飛ばし、本文の空白が連結結果に残ることを確認します。</summary>
    [Fact]
    public void 埋め込み式と連結式の空白を読み飛ばし引用文字列の本文の空白を保ちます()
    {
        const string input =
            """
            "合計: ${ 2 + 3 }  円" + "です"
            """;
        var tested = ArrangeFor埋め込み式と連結式の空白を読み飛ばし引用文字列の本文の空白を保ちます(spaces);

        var result = tested.Parse(new Cursol(input));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be("合計: 5  円です");
        result.Cursol.Index.Should().Be(input.Length);
    }

    /// <summary>加算式を埋め込める引用文字列をつなぐ規則を組み立てます。</summary>
    /// <param name="space">加算式と引用文字列の外側で消費する空白の規則。</param>
    static Parser<string> ArrangeFor埋め込み式と連結式の空白を読み飛ばし引用文字列の本文の空白を保ちます(CharParser space)
    {
        var addition = new WithWhiteSpaceParser<int>(space, ArrangeAdditionParser().WithWhiteSpace(space));
        var quoted = CreateInterpolatedStringParser(addition).Raw();
        return CreateConcatenationParser(quoted, quoted).WithWhiteSpace(space);
    }

    /// <summary>同じ規則で「ab」と「a b」を続けて読み、後者の文字間では親の空白規則が働くことを確認します。</summary>
    [Fact]
    public void 同じ規則を最初だけRawにしても二度目は親の空白規則を引き継ぎます()
    {
        const string input = "ab a b";
        var shared = ArrangeAbParser();
        var tested = SequenceParser.Create(shared.Raw(), shared).WithWhiteSpace(spaces);

        var result = tested.Parse(new Cursol(input));

        (result.IsSuccess, result.Cursol.Index).Should().Be((true, input.Length));
        result.Parsed.Should().Be(('b', 'b'));
    }

    /// <summary>後置空白の失敗が入力を消費しても、最後に成功した空白の直後にとどまります。</summary>
    [Fact]
    public void 子の後の空白パーサーが消費して失敗しても最後に成功した位置を返します()
    {
        var (tested, 呼び出し位置) = ArrangeFor子の後の空白パーサーが消費して失敗しても最後に成功した位置を返します();

        var result = tested.Parse(new Cursol("あ__!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be('あ');
        result.Cursol.Index.Should().Be(3);
        result.Cursol.Current.Should().Be('!');
        呼び出し位置.Should().Equal(1, 2, 3);
    }

    /// <summary>下線に一致し、失敗時にも進む空白規則の呼び出し位置を記録します。</summary>
    (Parser<char> Tested, List<int> Positions) ArrangeFor子の後の空白パーサーが消費して失敗しても最後に成功した位置を返します()
    {
        var 呼び出し位置 = new List<int>();
        var whitespace = CallbackCharParser.RecordPositions(呼び出し位置, ConsumeUnderscore);
        var tested = hiraganaA.WithWhiteSpace(whitespace);
        return (tested, 呼び出し位置);
    }

    /// <summary>子の直後で最初の空白が失敗すると、それ以上試さず子の直後にとどまる。</summary>
    [Fact]
    public void 後置空白が初回に消費して失敗したら子の直後の位置を返します()
    {
        var (tested, 呼び出し位置) = ArrangeFor後置空白が初回に消費して失敗したら子の直後の位置を返します();

        var result = tested.Parse(new Cursol("あ!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be('あ');
        result.Cursol.Index.Should().Be(1);
        result.Cursol.Current.Should().Be('!');
        呼び出し位置.Should().Equal(1);
    }

    /// <summary>消費後に常に失敗する空白規則の呼び出し位置を記録します。</summary>
    (Parser<char> Tested, List<int> Positions) ArrangeFor後置空白が初回に消費して失敗したら子の直後の位置を返します()
    {
        var 呼び出し位置 = new List<int>();
        var tested = hiraganaA.WithWhiteSpace(CallbackCharParser.RecordPositions(呼び出し位置, _ => (false, '?', 1)));
        return (tested, 呼び出し位置);
    }

    /// <summary>子の成功後に空白規則が投げた例外は、同じインスタンスとして呼び出し側へ届く。</summary>
    [Fact]
    public void 後置空白の例外はそのまま伝播します()
    {
        var (tested, exception) = ArrangeFor後置空白の例外はそのまま伝播します();

        var parse = () => tested.Parse(new Cursol("あ!"));

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
    }

    /// <summary>子の成功後に固定の例外を投げる空白規則を用意します。</summary>
    (Parser<char> Tested, InvalidOperationException Exception) ArrangeFor後置空白の例外はそのまま伝播します()
    {
        var exception = new InvalidOperationException();
        var tested = hiraganaA.WithWhiteSpace(new CallbackCharParser((_, _) => throw exception));
        return (tested, exception);
    }

    /// <summary>後置空白を二文字の単語で定義しても、一致する限り繰り返し読み飛ばす。</summary>
    [Fact]
    public void 文字列を返す複数文字の空白規則を繰り返し読み飛ばします()
    {
        var tested = publicWord.WithWhiteSpace(new WordParser("__"));

        var result = tested.Parse(new Cursol("public____!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be("public");
        result.Cursol.Index.Should().Be(10);
        result.Cursol.Current.Should().Be('!');
    }

    /// <summary>後置空白を設定しても、子に一致する文字より前の下線は読み飛ばさない。</summary>
    [Fact]
    public void 子の前にある空白は読み飛ばしません()
    {
        var tested = hiraganaA.WithWhiteSpace(underscores);

        tested.Parse(new Cursol("_あ")).IsSuccess.Should().BeFalse();
    }

    /// <summary>後置空白に下線だけを指定すると、単語を結果に残し、通常の空白の手前で止まる。</summary>
    [Fact]
    public void 子の値を返して文法で指定した後置空白だけを読み飛ばします()
    {
        var tested = publicWord.WithWhiteSpace(underscores);

        var result = tested.Parse(new Cursol("public__ !"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be("public");
        result.Cursol.Index.Should().Be(8);
        result.Cursol.Current.Should().Be(' ');
    }

    /// <summary>大文字小文字を区別しない単語の後で下線を読み飛ばしても、結果には入力の大文字が残る。</summary>
    [Fact]
    public void 大文字小文字を無視する子の値を返して指定した後置空白を読み飛ばします()
    {
        var tested = new WordParser("public", true).WithWhiteSpace(underscores);

        var result = tested.Parse(new Cursol("PUBLIC_"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be("PUBLIC");
        result.Cursol.Index.Should().Be(7);
    }

    /// <summary>空の単語が成功した場合も、空文字列を結果にして後続の下線を消費する。</summary>
    [Fact]
    public void 子が空の文字列で成功しても指定した後置空白を読み飛ばします()
    {
        var tested = new WordParser("").WithWhiteSpace(underscores);

        var result = tested.Parse(new Cursol("__x"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeEmpty();
        result.Cursol.Index.Should().Be(2);
    }

    /// <summary>子がカーソルを進めてから失敗しても、空白規則を一度も呼ばずに失敗する。</summary>
    [Fact]
    public void 子が入力を消費して失敗したら後置空白は読みません()
    {
        var (tested, countWhiteSpaceCalls) = ArrangeFor子が入力を消費して失敗したら後置空白は読みません();

        var result = tested.Parse(new Cursol("あ_!"));

        result.IsSuccess.Should().BeFalse();
        countWhiteSpaceCalls().Should().Be(0);
    }

    /// <summary>消費して失敗する子に、呼び出し回数を観測できる空白規則を指定します。</summary>
    static (Parser<char> Tested, Func<int> CountWhiteSpaceCalls) ArrangeFor子が入力を消費して失敗したら後置空白は読みません()
    {
        var (whitespace, countCalls) = CallbackCharParser.RecordCallCount((current, _) => ConsumeUnderscore(current));
        var tested = new CallbackCharParser((_, _) => (false, '?', 1)).WithWhiteSpace(whitespace);
        return (tested, countCalls);
    }

    /// <summary>末尾の Raw 境界を持つシーケンスで確認する要素数。</summary>
    public static TheoryData<int> RawSequenceArities => [2, 3, 4, 5, 6, 7, 8, 9, 10];

    /// <summary>末尾の Raw 境界を保ったまま、外側の各境界で空白を一度ずつ読み飛ばします。</summary>
    /// <param name="count">末尾の Raw 境界を含む、外側のシーケンスの要素数。</param>
    [Theory]
    [MemberData(nameof(RawSequenceArities))]
    public void 末尾のRaw境界を保ち各境界の空白を一度ずつ読みます(int count)
    {
        var (parse, prefix, positions) = ArrangeFor末尾のRaw境界を保ち各境界の空白を一度ずつ読みます(count);

        var result = parse(new Cursol(prefix + "bc_!"));

        result.IsSuccess.Should().BeTrue();
        result.Index.Should().Be(2 * count + 1);
        positions.Should().Equal(
            Enumerable.Range(1, 2 * (count - 1)).Append(2 * count).Append(2 * count + 1));
    }

    /// <summary>末尾を Raw にしたシーケンスで、空白規則を呼んだ位置を観測します。</summary>
    /// <param name="count">末尾の子を含めた要素数。</param>
    static (Func<Cursol, (bool IsSuccess, int Index)> Parse, string Prefix, List<int> Positions)
        ArrangeFor末尾のRaw境界を保ち各境界の空白を一度ずつ読みます(int count)
    {
        var positions = new List<int>();
        var whitespace = CallbackCharParser.RecordPositions(positions, ConsumeUnderscore);
        return (ArrangeRawTailSequence(count, whitespace), ArrangeRawTailPrefix(count), positions);
    }

    /// <summary>成功後に同じパーサーを再利用しても、末尾の Raw の内部にある空白は読み飛ばさず開始位置に戻ります。</summary>
    /// <param name="count">末尾の Raw 境界を含む、外側のシーケンスの要素数。</param>
    [Theory]
    [MemberData(nameof(RawSequenceArities))]
    public void 末尾のRaw内に空白があると開始位置に戻ります(int count)
    {
        var (parse, prefix) = ArrangeFor末尾のRaw内に空白があると開始位置に戻ります(count);
        var start = new Cursol(prefix + "b_c!");
        parse(new Cursol(prefix + "bc_!"));

        var result = parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Index.Should().Be(start.Index);
    }

    /// <summary>末尾を Raw にし、外側で下線を読み飛ばすシーケンスを用意します。</summary>
    /// <param name="count">末尾の子を含めた要素数。</param>
    static (Func<Cursol, (bool IsSuccess, int Index)> Parse, string Prefix)
        ArrangeFor末尾のRaw内に空白があると開始位置に戻ります(int count)
    {
        var whitespace = new CallbackCharParser((current, _) => ConsumeUnderscore(current));
        return (ArrangeRawTailSequence(count, whitespace), ArrangeRawTailPrefix(count));
    }

    /// <summary>子に指定したハイフンに続き、未指定の子の後では親から継いだ下線を消費します。</summary>
    [Fact]
    public void 子が明示した空白と未指定の子が引き継いだ空白を読み飛ばします()
    {
        var tested = ArrangeSequenceWithExplicitChildWhitespace();

        var result = tested.Parse(new Cursol("public-static_!"));

        result.IsSuccess.Should().BeTrue();
        result.Cursol.Index.Should().Be(14);
        result.Parsed.Should().Be(("public", "static"));
        result.Cursol.Current.Should().Be('!');
    }

    /// <summary>ハイフンを指定した子の後に親の下線が残ると、次の単語には一致せず先頭へ戻ります。</summary>
    [Fact]
    public void 子が明示した空白の後では親の空白規則を追加適用しません()
    {
        var tested = ArrangeSequenceWithExplicitChildWhitespace();

        var result = tested.Parse(new Cursol("public-_static_!"));

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Index.Should().Be(0);
    }

    /// <summary>入れ子の単語の間では内側の親の下線規則を、外側の境界ではハイフン規則を使う。</summary>
    [Fact]
    public void 入れ子の未指定の子は最も近い親の空白規則を引き継ぎます()
    {
        var nested = ArrangeTwoWordSequence(publicWord).WithWhiteSpace(underscores);
        var tested = ArrangeFor入れ子の未指定の子は最も近い親の空白規則を引き継ぎます(nested).WithWhiteSpace(hyphens);

        var result = tested.Parse(new Cursol("public_static_int-!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be((("public", "static"), "int"));
        result.Cursol.Index.Should().Be(18);
        result.Cursol.Current.Should().Be('!');
    }

    /// <summary>空白規則を持つ内側のシーケンスに、外側の最後の単語を続けます。</summary>
    /// <param name="nested">最初の二語を読む内側のシーケンス。</param>
    static SequenceParser<(string, string), string> ArrangeFor入れ子の未指定の子は最も近い親の空白規則を引き継ぎます(
        Parser<(string, string)> nested)
        => SequenceParser.Create(nested, new WordParser("int"));

    /// <summary>空白規則を再指定した結果は最後に指定したハイフンだけを読み飛ばします。</summary>
    [Fact]
    public void 空白規則の再指定は最後の指定だけを使います()
    {
        var previous = publicWord.WithWhiteSpace(underscores);
        var tested = previous.WithWhiteSpace(hyphens);

        var latest = tested.Parse(new Cursol("public-_!"));
        var withoutPrevious = tested.Parse(new Cursol("public_-!"));

        latest.IsSuccess.Should().BeTrue();
        latest.Parsed.Should().Be("public");
        latest.Cursol.Index.Should().Be(7);
        latest.Cursol.Current.Should().Be('_');
        withoutPrevious.IsSuccess.Should().BeTrue();
        withoutPrevious.Parsed.Should().Be("public");
        withoutPrevious.Cursol.Index.Should().Be(6);
        withoutPrevious.Cursol.Current.Should().Be('_');
    }

    /// <summary>再指定を行った後も、設定前の単語と以前の設定版はそれぞれの空白の扱いを保ちます。</summary>
    [Fact]
    public void 空白規則を再指定しても元のパーサーと以前の設定版は変わりません()
    {
        var previous = publicWord.WithWhiteSpace(underscores);
        var latest = previous.WithWhiteSpace(hyphens);

        latest.Parse(new Cursol("public-_!"));
        latest.Parse(new Cursol("public_-!"));

        var previousResult = previous.Parse(new Cursol("public_-!"));
        var originalResult = publicWord.Parse(new Cursol("public_!"));

        previousResult.IsSuccess.Should().BeTrue();
        previousResult.Parsed.Should().Be("public");
        previousResult.Cursol.Index.Should().Be(7);
        previousResult.Cursol.Current.Should().Be('-');
        originalResult.IsSuccess.Should().BeTrue();
        originalResult.Parsed.Should().Be("public");
        originalResult.Cursol.Index.Should().Be(6);
        originalResult.Cursol.Current.Should().Be('_');
    }

    /// <summary>シーケンスの空白規則を再指定すると、子の境界と末尾で最後の指定を使う。</summary>
    [Fact]
    public void 組み合わせたパーサーの空白規則の再指定は子にも後の規則を使います()
    {
        var sequence = ArrangeTwoWordSequence(publicWord);
        var tested = sequence.WithWhiteSpace(underscores).WithWhiteSpace(hyphens);

        var result = tested.Parse(new Cursol("public-static-!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(("public", "static"));
        result.Cursol.Current.Should().Be('!');
    }

    /// <summary>同じ単語パーサーを異なる空白規則の親で共有しても、各親と単語単体の結果は干渉しない。</summary>
    [Fact]
    public void 共有する子を異なる空白規則の親で再利用しても他の利用箇所を変えません()
    {
        var (shared, underscores, hyphens) = ArrangeFor共有する子を異なる空白規則の親で再利用しても他の利用箇所を変えません(firstSpace: '_', secondSpace: '-');

        ParseResult<(string, string)>[] parentResults =
            [
                underscores.Parse(new Cursol("public_static_!")),
                hyphens.Parse(new Cursol("public-static-!")),
                underscores.Parse(new Cursol("public_static_!"))
            ];
        var original = shared.Parse(new Cursol("public_!"));

        parentResults.Should().AllSatisfy(result =>
        {
            result.IsSuccess.Should().BeTrue();
            result.Parsed.Should().Be(("public", "static"));
            result.Cursol.Index.Should().Be(14);
            result.Cursol.Current.Should().Be('!');
        });

        original.IsSuccess.Should().BeTrue();
        original.Parsed.Should().Be("public");
        original.Cursol.Index.Should().Be(6);
        original.Cursol.Current.Should().Be('_');
    }

    /// <summary>同じ単語パーサーを子として共有する二つのシーケンスを用意します。</summary>
    /// <param name="firstSpace">最初の親が消費する空白文字。</param>
    /// <param name="secondSpace">次の親が消費する空白文字。</param>
    static (WordParser Shared, Parser<(string, string)> Underscores, Parser<(string, string)> Hyphens) ArrangeFor共有する子を異なる空白規則の親で再利用しても他の利用箇所を変えません(char firstSpace, char secondSpace)
    {
        var shared = new WordParser("public");
        var underscores =
            ArrangeTwoWordSequence(shared)
                .WithWhiteSpace(new CharParser(firstSpace));
        var hyphens =
            ArrangeTwoWordSequence(shared)
                .WithWhiteSpace(new CharParser(secondSpace));
        return (shared, underscores, hyphens);
    }

    /// <summary>単語に含まれる下線は照合値に残し、後ろに続く下線は空白として消費します。</summary>
    [Fact]
    public void 単語に含まれる下線を値に残し後置の下線を読み飛ばします()
    {
        var tested = new WordParser("public_static").WithWhiteSpace(underscores);

        var result = tested.Parse(new Cursol("public_static_!"));

        result.IsSuccess.Should().BeTrue();
        result.Cursol.Index.Should().Be(14);
        result.Parsed.Should().Be("public_static");
        result.Cursol.Current.Should().Be('!');
    }

    /// <summary>単語の定義に下線がない場合は、語中で下線を読み飛ばさず開始位置で失敗します。</summary>
    [Fact]
    public void 空白規則は単語の文字列内部に適用されません()
    {
        var tested = new WordParser("publicstatic").WithWhiteSpace(underscores);

        var result = tested.Parse(new Cursol("public_static_!"));

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Index.Should().Be(0);
    }

    /// <summary>後置空白が同じ位置で成功すると、反復を続けず InvalidOperationException を投げる。</summary>
    [Fact]
    public void 空白が入力を消費せず成功したら例外を投げます()
    {
        var tested = ArrangeFor空白が入力を消費せず成功したら例外を投げます();
        var parse = () => tested.Parse(new Cursol("a"));

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>一文字を読んだ後に、位置を進めず一度だけ成功する空白規則を使います。</summary>
    static Parser<char> ArrangeFor空白が入力を消費せず成功したら例外を投げます()
        => new CharParser('a').WithWhiteSpace(CallbackCharParser.SucceedWithoutConsumingOnce(' '));

    /// <summary>外部派生パーサーで、子の値を変えずに基底 API の解析結果を引き継ぎます。</summary>
    static Parser<string?> ArrangeNullChildForwarder()
        => new ConvertingChildParser<string?, string?>(new NullStringParser(), it => it);

    /// <summary>同じ引用符を開始と終了に使い、その内側の文字を順に取得します。</summary>
    /// <param name="quoteCharacter">本文の前後を囲む文字。</param>
    static SequenceParser<char, IEnumerable<char>, char> ArrangeQuotedSequence(char quoteCharacter)
    {
        var quote = new CharParser(quoteCharacter);
        var body = new ZeroOrMoreParser<char>(new ConditionalCharParser(it => it != quoteCharacter));
        return SequenceParser.Create(quote, body, quote);
    }

    /// <summary>加算記号で区切った左右の文字列を連結します。</summary>
    /// <param name="left">記号の左側にある文字列の規則。</param>
    /// <param name="right">記号の右側にある文字列の規則。</param>
    static ParserConverter<(string, char, string), string> CreateConcatenationParser(
        Parser<string> left,
        Parser<string> right)
        => ParserConverter.Create(
            SequenceParser.Create(left, new CharParser('+'), right),
            it => it.Item1 + it.Item3);

    /// <summary>連続する数字を一つの数値として読み、加算項の合計を返す規則を組み立てます。</summary>
    static Parser<int> ArrangeAdditionParser()
    {
        var number = CreateNumberParser();
        var addend =
            ParserConverter.Create(
                SequenceParser.Create(new CharParser('+'), number),
                it => it.Item2);
        return ParserConverter.Create(
            SequenceParser.Create(number, new ZeroOrMoreParser<int>(addend)),
            it => it.Item1 + it.Item2.Sum());
    }

    /// <summary>数字の間の空白を読み飛ばさず、連続する数字を一つの整数に変換します。</summary>
    static Parser<int> CreateNumberParser()
        => ParserConverter.Create(
            new OneOrMoreParser<char>(new ConditionalCharParser(char.IsAsciiDigit)).Raw(),
            it => int.Parse(new string([.. it]), CultureInfo.InvariantCulture));

    /// <summary>引用符内で本文の文字と埋め込み式を読み分け、出現順に文字列につなぎます。</summary>
    /// <param name="addition">埋め込みの開始記号を読んだ直後から適用する加算式の規則。</param>
    static Parser<string> CreateInterpolatedStringParser(Parser<int> addition)
    {
        var textCharacter =
            ParserConverter.Create(
                new ConditionalCharParser(it => it is not ('"' or '$')),
                it => it.ToString());
        var interpolation =
            ParserConverter.Create(
                SequenceParser.Create(new WordParser("${"), addition, new CharParser('}')),
                it => it.Item2.ToString(CultureInfo.InvariantCulture));
        var content = new ZeroOrMoreParser<string>(new OrParser<string>(textCharacter, interpolation));
        var quote = new CharParser('"');
        return ParserConverter.Create(
            SequenceParser.Create(quote, content, quote),
            it => string.Concat(it.Item2));
    }

    /// <summary>a と b を順に読み、二文字目を解析値として返します。</summary>
    static ParserConverter<(char, char), char> ArrangeAbParser()
        => ParserConverter.Create(
            SequenceParser.Create(new CharParser('a'), new CharParser('b')),
            it => it.Item2);

    /// <summary>最初の語だけにハイフンの空白規則を指定し、シーケンス全体には下線を指定します。</summary>
    Parser<(string, string)> ArrangeSequenceWithExplicitChildWhitespace()
        => ArrangeTwoWordSequence(publicWord.WithWhiteSpace(hyphens)).WithWhiteSpace(underscores);

    /// <summary>先の単語に static を続ける二語の文法を作ります。</summary>
    /// <param name="first">シーケンスの先頭で適用する単語の規則。</param>
    static SequenceParser<string, string> ArrangeTwoWordSequence(Parser<string> first)
        => SequenceParser.Create(first, new WordParser("static"));

    /// <summary>指定の要素数で、末尾の二文字だけに Raw を適用したシーケンスを組み立てます。</summary>
    /// <param name="count">末尾の子を含めた要素数。2 から 10 まで。</param>
    /// <param name="whitespace">外側に設定する空白規則。</param>
    static Func<Cursol, (bool IsSuccess, int Index)> ArrangeRawTailSequence(int count, CallbackCharParser whitespace)
    {
        var child = new CharParser('a');
        var last = SequenceParser.Create(new CharParser('b'), new CharParser('c')).Raw();
        return count switch
        {
            2 => Observe(SequenceParser.Create(child, last)),
            3 => Observe(SequenceParser.Create(child, child, last)),
            4 => Observe(
                new SequenceParser<char, char, char, (char, char)>(child, child, child, last)),
            5 => Observe(
                new SequenceParser<char, char, char, char, (char, char)>(child, child, child, child, last)),
            6 => Observe(
                new SequenceParser<char, char, char, char, char, (char, char)>(child, child, child, child, child, last)),
            7 => Observe(
                new SequenceParser<char, char, char, char, char, char, (char, char)>(
                    child, child, child, child, child, child, last)),
            8 => Observe(
                new SequenceParser<char, char, char, char, char, char, char, (char, char)>(
                    child, child, child, child, child, child, child, last)),
            9 => Observe(
                new SequenceParser<char, char, char, char, char, char, char, char, (char, char)>(
                    child, child, child, child, child, child, child, child, last)),
            10 => Observe(
                new SequenceParser<char, char, char, char, char, char, char, char, char, (char, char)>(
                    child, child, child, child, child, child, child, child, child, last)),
            _ => throw new ArgumentOutOfRangeException(nameof(count))
        };

        Func<Cursol, (bool IsSuccess, int Index)> Observe<T>(Parser<T> sequence)
            => ObserveParseEnd(sequence.WithWhiteSpace(whitespace));
    }

    /// <summary>解析の成否と終了位置を共通の型へ取り出します。</summary>
    /// <typeparam name="T">設定済みのパーサーが返す値の型。</typeparam>
    /// <param name="parser">各入力に適用するパーサー。</param>
    static Func<Cursol, (bool IsSuccess, int Index)> ObserveParseEnd<T>(Parser<T> parser)
        => start =>
        {
            var result = parser.Parse(start);
            return (result.IsSuccess, result.Cursol.Index);
        };

    /// <summary>下線だけに一致し、成否にかかわらず一文字消費します。</summary>
    /// <param name="current">解析開始位置の入力文字。</param>
    static (bool IsSuccess, char Parsed, int Step) ConsumeUnderscore(char current)
        => (current == '_', current, 1);

    /// <summary>末尾の Raw を試す入力の手前に、空白付きの要素を並べます。</summary>
    /// <param name="count">末尾の子も含めたシーケンスの要素数。</param>
    static string ArrangeRawTailPrefix(int count) => string.Concat(Enumerable.Repeat("a_", count - 1));
}
