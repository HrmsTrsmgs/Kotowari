using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Marimo.Kotowari.Tests.Core;
using System.Globalization;
using Xunit;

namespace Marimo.Kotowari.Tests;

/// <summary>基底パーサーを介した子の解析、後置空白の読み飛ばしと規則の継承を検証する。</summary>
public class Parserのテスト
{
    /// <summary>派生パーサーは子が読んだ単語を文字数に変換し、子の終了位置を返せる。</summary>
    [Fact]
    public void 派生パーサーは異なる結果型の子を解析して値と消費位置を返せます()
    {
        Parser<int> tested = new ConvertingChildParser<string, int>(new WordParser("abc"), it => it.Length);
        var start = new Cursol("abc!");

        ParseResult<int> result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(3);
        (result.Cursol == start.GoFoward(3)).Should().BeTrue();
    }

    /// <summary>子が一文字進んで null を返す場合、成功なら値を取得でき、失敗なら取得できない。</summary>
    /// <param name="input">解析に渡す入力文字列。</param>
    /// <param name="isSuccess">この入力で期待する成功フラグ。</param>
    [Theory]
    [InlineData("a!", true)]
    [InlineData("b!", false)]
    public void 派生パーサーは子のnull成功と消費した失敗を戻り値で区別できます(string input, bool isSuccess)
    {
        Parser<string?> tested = new ConvertingChildParser<string?, string?>(new NullStringParser(), it => it);
        var start = new Cursol(input);

        ParseResult<string?> result = tested.Parse(start);

        result.IsSuccess.Should().Be(isSuccess);
        (result.Cursol == start.GoFoward(1)).Should().BeTrue();
        if (isSuccess)
        {
            result.Parsed.Should().BeNull();
        }
        else
        {
            var readParsed = () => result.Parsed;

            readParsed.Should().Throw<InvalidOperationException>();
        }
    }

    /// <summary>子と空白規則がともに null を返しても、子の成功値と最後の空白の直後の位置を保つ。</summary>
    [Fact]
    public void 子と後置空白がnullで成功しても子の値と空白の消費を保ちます()
    {
        var tested = ParserConverter.Create<string?, char>(new CharParser('a'), _ => null)
            .WithWhiteSpace(ParserConverter.Create<string?, char>(new CharParser('_'), _ => null));

        var result = tested.Parse(new Cursol("a__!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeNull();
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>親シーケンスに指定した下線を各単語の後で読み飛ばし、次の記号を残す。</summary>
    [Fact]
    public void 親に指定した空白規則を未指定の子が引き継ぎます()
    {
        var tested = SequenceParser.Create(
            new WordParser("public"),
            new WordParser("static"))
            .WithWhiteSpace(new CharParser('_'));

        var result = tested.Parse(new Cursol("public__static_!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(("public", "static"));
        result.Cursol.Index.Should().Be(15);
        result.Cursol.Current.Should().Be('!');
    }

    /// <summary>後置空白の試行が失敗時にも進む場合、結果には最後に空白に一致した位置だけを反映する。</summary>
    [Fact]
    public void Rawは引用符内の空白を本文に残し閉じ引用符の後の空白を消費します()
    {
        const string input = "\"  a b  \"  ";
        const char quoteCharacter = '"';
        var quote = new CharParser(quoteCharacter);
        var body = new ZeroOrMoreParser<char>(new ConditionalCharParser(it => it != quoteCharacter));
        var quoted = SequenceParser.Create(quote, body, quote);
        var tested =
            ParserConverter.Create(
                quoted.Raw().WithWhiteSpace(new CharParser(' ')),
                it => new string([.. it.Item2]));

        var result = tested.Parse(new Cursol(input));

        result.IsSuccess.Should().BeTrue();
        result.Cursol.Index.Should().Be(input.Length);
        result.Parsed.Should().Be("  a b  ");
    }

    [Fact]
    public void Rawを指定した数字列は空白の手前の数字を返して次の数字を残します()
    {
        var tested =
            new OneOrMoreParser<char>(new ConditionalCharParser(char.IsDigit))
                .Raw()
                .WithWhiteSpace(new CharParser(' '));

        var result = tested.Parse(new Cursol("1 2"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('1');
        result.Cursol.Index.Should().Be(2);
        result.Cursol.Current.Should().Be('2');
    }

    /// <summary>反復する加算項でも演算子の前後にある空白を読み飛ばせることを、合計と終了位置で確認します。</summary>
    [Fact]
    public void 加算式全体に指定した空白規則で項を末尾まで読み取り合計を返します()
    {
        const string input = "2 + 3";
        var tested = CreateAdditionParser().WithWhiteSpace(new CharParser(' '));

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
        var space = new CharParser(' ');
        var addition = new WithWhiteSpaceParser<int>(space, CreateAdditionParser().WithWhiteSpace(space));
        var quoted = CreateInterpolatedStringParser(addition).Raw();
        var concatenation =
            ParserConverter.Create(
                SequenceParser.Create(quoted, new CharParser('+'), quoted),
                it => it.Item1 + it.Item3);
        var tested = concatenation.WithWhiteSpace(space);

        var result = tested.Parse(new Cursol(input));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be("合計: 5  円です");
        result.Cursol.Index.Should().Be(input.Length);
    }

    /// <summary>連続する数字を一つの数値として読み、加算項の合計を返す規則を組み立てます。</summary>
    static Parser<int> CreateAdditionParser()
    {
        var digits = new OneOrMoreParser<char>(new ConditionalCharParser(char.IsAsciiDigit));
        var number =
            ParserConverter.Create(
                digits.Raw(),
                it => int.Parse(new string([.. it]), CultureInfo.InvariantCulture));
        var addend =
            ParserConverter.Create(
                SequenceParser.Create(new CharParser('+'), number),
                it => it.Item2);
        return ParserConverter.Create(
            SequenceParser.Create(number, new ZeroOrMoreParser<int>(addend)),
            it => it.Item1 + it.Item2.Sum());
    }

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

    /// <summary>同じ規則で「ab」と「a b」を続けて読み、後者の文字間では親の空白規則が働くことを確認します。</summary>
    [Fact]
    public void 同じ規則を最初だけRawにしても二度目は親の空白規則を引き継ぎます()
    {
        const string input = "ab a b";
        var shared =
            ParserConverter.Create(
                SequenceParser.Create(new CharParser('a'), new CharParser('b')),
                it => it.Item2);
        var tested =
            SequenceParser.Create(shared.Raw(), shared)
                .WithWhiteSpace(new CharParser(' '));

        var result = tested.Parse(new Cursol(input));

        (result.IsSuccess, result.Cursol.Index).Should().Be((true, input.Length));
        result.Parsed.Should().Be(('b', 'b'));
    }

    [Fact]
    public void 子の後の空白パーサーが消費して失敗しても最後に成功した位置を返します()
    {
        var 呼び出し位置 = new List<int>();
        var tested = new CharParser('あ').WithWhiteSpace(new CallbackCharParser((current, index) =>
        {
            呼び出し位置.Add(index);
            return (current == '_', current, 1);
        }));

        var result = tested.Parse(new Cursol("あ__!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be('あ');
        result.Cursol.Index.Should().Be(3);
        result.Cursol.Current.Should().Be('!');
        呼び出し位置.Should().Equal(1, 2, 3);
    }

    /// <summary>子の直後で最初の空白が失敗すると、それ以上試さず子の直後にとどまる。</summary>
    [Fact]
    public void 後置空白が初回に消費して失敗したら子の直後の位置を返します()
    {
        var 呼び出し位置 = new List<int>();
        var tested = new CharParser('あ').WithWhiteSpace(new CallbackCharParser((_, index) =>
        {
            呼び出し位置.Add(index);
            return (false, '?', 1);
        }));

        var result = tested.Parse(new Cursol("あ!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be('あ');
        result.Cursol.Index.Should().Be(1);
        result.Cursol.Current.Should().Be('!');
        呼び出し位置.Should().Equal(1);
    }

    /// <summary>子の成功後に空白規則が投げた例外は、同じインスタンスとして呼び出し側へ届く。</summary>
    [Fact]
    public void 後置空白の例外はそのまま伝播します()
    {
        var exception = new InvalidOperationException();
        var tested = new CharParser('あ').WithWhiteSpace(new CallbackCharParser((_, _) => throw exception));

        var parse = () => tested.Parse(new Cursol("あ!"));

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
    }

    /// <summary>後置空白を二文字の単語で定義しても、一致する限り繰り返し読み飛ばす。</summary>
    [Fact]
    public void 文字列を返す複数文字の空白規則を繰り返し読み飛ばします()
    {
        var tested = new WordParser("public").WithWhiteSpace(new WordParser("__"));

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
        var tested = new CharParser('あ').WithWhiteSpace(new CharParser('_'));

        tested.Parse(new Cursol("_あ")).IsSuccess.Should().BeFalse();
    }

    /// <summary>後置空白に下線だけを指定すると、単語を結果に残し、通常の空白の手前で止まる。</summary>
    [Fact]
    public void 子の値を返して文法で指定した後置空白だけを読み飛ばします()
    {
        var tested = new WordParser("public").WithWhiteSpace(new CharParser('_'));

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
        var tested = new WordParser("public", true).WithWhiteSpace(new CharParser('_'));

        var result = tested.Parse(new Cursol("PUBLIC_"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be("PUBLIC");
        result.Cursol.Index.Should().Be(7);
    }

    /// <summary>空の単語が成功した場合も、空文字列を結果にして後続の下線を消費する。</summary>
    [Fact]
    public void 子が空の文字列で成功しても指定した後置空白を読み飛ばします()
    {
        var tested = new WordParser("").WithWhiteSpace(new CharParser('_'));

        var result = tested.Parse(new Cursol("__x"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeEmpty();
        result.Cursol.Index.Should().Be(2);
    }

    /// <summary>子がカーソルを進めてから失敗しても、空白規則を一度も呼ばずに失敗する。</summary>
    [Fact]
    public void 子が入力を消費して失敗したら後置空白は読みません()
    {
        var 空白の呼び出し回数 = 0;
        var tested = new CallbackCharParser((_, _) => (false, '?', 1))
            .WithWhiteSpace(new CallbackCharParser((current, _) =>
            {
                ++空白の呼び出し回数;
                return (current == '_', current, 1);
            }));

        var result = tested.Parse(new Cursol("あ_!"));

        result.IsSuccess.Should().BeFalse();
        空白の呼び出し回数.Should().Be(0);
    }

    /// <summary>末尾をRawで保護し、既存の空白境界だけを一度ずつ読みます。</summary>
    /// <param name="count">末尾のRaw境界を含む外側Sequenceの要素数。</param>
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    public void 末尾のRaw境界を保ち各境界の空白を一度ずつ読みます(int count)
    {
        var positions = new List<int>();
        var whitespace = new CallbackCharParser((current, index) =>
        {
            positions.Add(index);
            return (current == '_', current, 1);
        });
        var child = new CharParser('a');
        var last = new SequenceParser<char, char>(new CharParser('b'), new CharParser('c')).Raw();
        Func<Cursol, (bool IsSuccess, int Index)> Observe<T>(Parser<T> parser)
            => start =>
            {
                var result = parser.Parse(start);
                return (result.IsSuccess, result.Cursol.Index);
            };

        var tested = count switch
        {
            2 => Observe(new SequenceParser<char, (char, char)>(child, last).WithWhiteSpace(whitespace)),
            3 => Observe(new SequenceParser<char, char, (char, char)>(child, child, last).WithWhiteSpace(whitespace)),
            4 => Observe(new SequenceParser<char, char, char, (char, char)>(child, child, child, last).WithWhiteSpace(whitespace)),
            5 => Observe(new SequenceParser<char, char, char, char, (char, char)>(child, child, child, child, last).WithWhiteSpace(whitespace)),
            6 => Observe(new SequenceParser<char, char, char, char, char, (char, char)>(child, child, child, child, child, last).WithWhiteSpace(whitespace)),
            7 => Observe(new SequenceParser<char, char, char, char, char, char, (char, char)>(child, child, child, child, child, child, last).WithWhiteSpace(whitespace)),
            8 => Observe(new SequenceParser<char, char, char, char, char, char, char, (char, char)>(child, child, child, child, child, child, child, last).WithWhiteSpace(whitespace)),
            9 => Observe(new SequenceParser<char, char, char, char, char, char, char, char, (char, char)>(child, child, child, child, child, child, child, child, last).WithWhiteSpace(whitespace)),
            10 => Observe(new SequenceParser<char, char, char, char, char, char, char, char, char, (char, char)>(child, child, child, child, child, child, child, child, child, last).WithWhiteSpace(whitespace)),
            _ => throw new ArgumentOutOfRangeException(nameof(count))
        };
        var prefix = string.Concat(System.Linq.Enumerable.Repeat("a_", count - 1));
        var expectedPositions = new List<int>();
        for (var i = 0; i < count - 1; i++)
        {
            expectedPositions.Add(2 * i + 1);
            expectedPositions.Add(2 * i + 2);
        }
        expectedPositions.Add(2 * count);
        expectedPositions.Add(2 * count + 1);

        var success = tested(new Cursol(prefix + "bc_!"));

        success.IsSuccess.Should().BeTrue();
        success.Index.Should().Be(2 * count + 1);
        positions.Should().Equal(expectedPositions);

        var failure = tested(new Cursol(prefix + "b_c!"));

        failure.IsSuccess.Should().BeFalse();
        failure.Index.Should().Be(0);
    }

    /// <summary>明示的にハイフンを指定した子には、親の下線規則を追加適用しない。</summary>
    /// <param name="input">解析に渡す入力文字列。</param>
    /// <param name="isSuccess">この入力で期待する成功フラグ。</param>
    /// <param name="index">解析後に期待する入力位置。</param>
    [Theory]
    [InlineData("public-static_!", true, 14)]
    [InlineData("public-_static_!", false, 0)]
    public void 子が明示した空白規則は親の規則より優先されます(string input, bool isSuccess, int index)
    {
        var tested = SequenceParser.Create(
            new WordParser("public").WithWhiteSpace(new CharParser('-')),
            new WordParser("static"))
            .WithWhiteSpace(new CharParser('_'));

        var result = tested.Parse(new Cursol(input));

        result.IsSuccess.Should().Be(isSuccess);
        result.Cursol.Index.Should().Be(index);
        if (isSuccess)
        {
            result.Parsed.Should().Be(("public", "static"));
            result.Cursol.Current.Should().Be('!');
        }
    }

    /// <summary>入れ子の単語の間では内側の親の下線規則を、外側の境界ではハイフン規則を使う。</summary>
    [Fact]
    public void 入れ子の未指定の子は最も近い親の空白規則を引き継ぎます()
    {
        var nested = SequenceParser.Create(new WordParser("public"), new WordParser("static"))
            .WithWhiteSpace(new CharParser('_'));
        var tested = SequenceParser.Create(nested, new WordParser("int"))
            .WithWhiteSpace(new CharParser('-'));

        var result = tested.Parse(new Cursol("public_static_int-!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be((("public", "static"), "int"));
        result.Cursol.Index.Should().Be(18);
        result.Cursol.Current.Should().Be('!');
    }

    /// <summary>後置空白の再指定は新しいパーサーにだけ効き、元の単語と先に設定した版は以前の挙動を保つ。</summary>
    [Fact]
    public void 空白規則の再指定は後の指定を使い元のパーサーと以前の設定版を変えません()
    {
        var original = new WordParser("public");
        var previous = original.WithWhiteSpace(new CharParser('_'));
        var tested = previous.WithWhiteSpace(new CharParser('-'));

        var latest = tested.Parse(new Cursol("public-_!"));
        var withoutPrevious = tested.Parse(new Cursol("public_-!"));
        var previousResult = previous.Parse(new Cursol("public_-!"));
        var originalResult = original.Parse(new Cursol("public_!"));

        latest.IsSuccess.Should().BeTrue();
        latest.Parsed.Should().Be("public");
        latest.Cursol.Index.Should().Be(7);
        latest.Cursol.Current.Should().Be('_');
        withoutPrevious.IsSuccess.Should().BeTrue();
        withoutPrevious.Parsed.Should().Be("public");
        withoutPrevious.Cursol.Index.Should().Be(6);
        withoutPrevious.Cursol.Current.Should().Be('_');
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
        var tested = SequenceParser.Create(new WordParser("public"), new WordParser("static"))
            .WithWhiteSpace(new CharParser('_'))
            .WithWhiteSpace(new CharParser('-'));

        var result = tested.Parse(new Cursol("public-static-!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(("public", "static"));
        result.Cursol.Current.Should().Be('!');
    }

    /// <summary>同じ単語パーサーを異なる空白規則の親で共有しても、各親と単語単体の結果は干渉しない。</summary>
    [Fact]
    public void 共有する子を異なる空白規則の親で再利用しても他の利用箇所を変えません()
    {
        var shared = new WordParser("public");
        var underscores = SequenceParser.Create(shared, new WordParser("static"))
            .WithWhiteSpace(new CharParser('_'));
        var hyphens = SequenceParser.Create(shared, new WordParser("static"))
            .WithWhiteSpace(new CharParser('-'));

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

    /// <summary>単語の途中にある下線は、単語自身の定義に含まれる場合だけ照合できる。</summary>
    /// <param name="word">照合する単語の定義。</param>
    /// <param name="expectedSuccess">この単語定義で期待する成功フラグ。</param>
    /// <param name="expectedIndex">解析後に期待する入力位置。</param>
    [Theory]
    [InlineData("public_static", true, 14)]
    [InlineData("publicstatic", false, 0)]
    public void 空白規則は単語の文字列内部に適用されません(string word, bool expectedSuccess, int expectedIndex)
    {
        var tested = new WordParser(word).WithWhiteSpace(new CharParser('_'));

        var result = tested.Parse(new Cursol("public_static_!"));

        result.IsSuccess.Should().Be(expectedSuccess);
        result.Cursol.Index.Should().Be(expectedIndex);
        if (expectedSuccess)
        {
            result.Parsed.Should().Be("public_static");
            result.Cursol.Current.Should().Be('!');
        }
    }

    /// <summary>後置空白が同じ位置で成功すると、反復を続けず InvalidOperationException を投げる。</summary>
    [Fact]
    public void 空白が入力を消費せず成功したら例外を投げます()
    {
        var attempts = 0;
        var 消費しない空白 = new CallbackCharParser((_, _) =>
        {
            if (++attempts > 1)
            {
                throw new NotSupportedException("反復が停止しませんでした");
            }

            return (IsSuccess: true, Parsed: ' ', Step: 0);
        });
        var tested = new CharParser('a').WithWhiteSpace(消費しない空白);
        var parse = () => tested.Parse(new Cursol("a"));

        parse.Should().Throw<InvalidOperationException>();
    }
}
