using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>2要素を順に照合するシーケンスの成功値と、単語が一致しない場合の失敗を検証する。</summary>
public class 要素を2つ持つSequenceParserのテスト
{
    /// <summary>二つの子がそれぞれ null で成功すれば、両方の null を持つタプルと二文字進んだ位置を返す。</summary>
    [Fact]
    public void 二つの子のnull成功値を保持します()
    {
        var tested = ArrangeFor二つの子のnull成功値を保持します(first: null, second: null);

        var result = tested.Parse(new Cursol("ab!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(((string?)null, (int?)null));
        result.Cursol.Index.Should().Be(2);
    }

    /// <summary>それぞれ一文字を消費する二つの子に、指定の成功値を返させます。</summary>
    /// <param name="first">最初の子が返す値。</param>
    /// <param name="second">次の子が返す値。</param>
    static SequenceParser<string?, int?> ArrangeFor二つの子のnull成功値を保持します(string? first, int? second)
        => SequenceParser.Create(
            ParserConverter.Create<string?, char>(new CharParser('a'), _ => first),
            ParserConverter.Create<int?, char>(new CharParser('b'), _ => second));

    /// <summary>選択を介して派生シーケンスを呼んでも、基底の二文字の照合と結果の大文字化が働く。</summary>
    [Fact]
    public void 組み合わせから呼んでも派生シーケンスの処理と基底実装を使います()
    {
        var (tested, parser) = ArrangeFor組み合わせから呼んでも派生シーケンスの処理と基底実装を使います();

        var result = tested.Parse(new Cursol("ab!"));

        result.Parsed.Should().Be(('A', 'B'));
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>二文字を大文字化する派生シーケンスを選択の子にします。</summary>
    static (OrParser<(char, char)> Tested, UpperCaseSequenceParser Parser) ArrangeFor組み合わせから呼んでも派生シーケンスの処理と基底実装を使います()
    {
        var parser = new UpperCaseSequenceParser();
        var tested = new OrParser<(char, char)>(parser);
        return (tested, parser);
    }

    /// <summary>後置空白を設定した派生シーケンスでも、上書きによる大文字化は失われない。</summary>
    [Fact]
    public void 空白規則を指定しても派生シーケンスの解析を使います()
    {
        var (parser, whiteSpace) = ArrangeFor空白規則を指定しても派生シーケンスの解析を使います();
        var tested = parser.WithWhiteSpace(whiteSpace);

        tested.Parse(new Cursol("ab!")).Parsed.Should().Be(('A', 'B'));
    }

    /// <summary>二文字を大文字化する派生シーケンスと空白規則を用意します。</summary>
    static (UpperCaseSequenceParser Parser, CharParser WhiteSpace) ArrangeFor空白規則を指定しても派生シーケンスの解析を使います()
        => (new(), new(' '));

    /// <summary>半角スペースを親の後置空白規則に指定した2語のシーケンスを保持します。</summary>
    readonly Parser<(string, string)> tested =
        SequenceParser.Create(new WordParser("public"), new WordParser("static"))
            .WithWhiteSpace(new CharParser(' '));


    /// <summary>空白区切りの public static を定義順の二要素として返し、入力末尾まで消費する。</summary>
    [Fact]
    public void 親に指定した空白規則で二つの単語を読み込み末尾まで進みます()
    {
        var result = tested.Parse(new Cursol("public static"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(("public", "static"));
        result.Cursol.Index.Should().Be("public static".Length);
    }

    /// <summary>どちらか一語だけが不一致のとき、親に空白を指定したシーケンスも失敗する。</summary>
    /// <param name="入力">一箇所の単語が一致しない入力列。</param>
    [Theory]
    [InlineData("publiac static")]
    [InlineData("public statiac")]
    public void 親に空白規則を指定してもいずれかの単語が一致しなければ失敗します(string 入力)
    {
        tested.Parse(new Cursol(入力)).IsSuccess.Should().BeFalse();
    }

    /// <summary>子が一文字進んで失敗しても文書途中の開始位置に戻し、失敗した子より先を呼ばない。</summary>
    /// <param name="失敗箇所">失敗を返す子の順番（1始まり）。</param>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void 子が消費して失敗しても開始位置に戻り後続は呼びません(int 失敗箇所)
    {
        var (tested, 呼び出し) = ArrangeFor子が消費して失敗しても開始位置に戻り後続は呼びません(失敗箇所);
        var start = new Cursol("_ab!").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(start);
        呼び出し.Should().Equal(
            from it in Enumerable.Range(1, 失敗箇所)
            select (it, it));
    }

    /// <summary>子が入力を消費した位置と呼び出し順を記録できるシーケンスを用意します。</summary>
    /// <param name="失敗箇所">一から数えた失敗する子の位置。</param>
    static (SequenceParser<char, char> Tested, List<(int 順番, int 位置)> Calls) ArrangeFor子が消費して失敗しても開始位置に戻り後続は呼びません(int 失敗箇所)
    {
        var 呼び出し = new List<(int 順番, int 位置)>();
        var 子パーサー = SequenceTestData.FailingChildren(失敗箇所, 呼び出し, step: 1);
        var tested = new SequenceParser<char, char>(子パーサー(1), 子パーサー(2));
        return (tested, 呼び出し);
    }

    /// <summary>最初または二番目の子が投げた例外をそのまま伝え、それ以降の子には到達しない。</summary>
    /// <param name="例外箇所">例外を投げる子の順番（1始まり）。</param>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void 子の例外をそのまま伝播し後続は呼びません(int 例外箇所)
    {
        var (tested, exception, 呼び出し) = ArrangeFor子の例外をそのまま伝播し後続は呼びません(例外箇所);

        var parse = () => tested.Parse(new Cursol("ab!"));

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
        呼び出し.Should().Equal(Enumerable.Range(1, 例外箇所));
    }

    /// <summary>指定の子が例外を投げるシーケンスと呼び出し履歴を用意します。</summary>
    /// <param name="例外箇所">一から数えた例外を投げる子の位置。</param>
    static (SequenceParser<char, char> Tested, InvalidOperationException Exception, List<int> Calls) ArrangeFor子の例外をそのまま伝播し後続は呼びません(int 例外箇所)
    {
        var exception = new InvalidOperationException();
        var 呼び出し = new List<int>();
        var 子パーサー = SequenceTestData.ThrowingChildren(例外箇所, exception, 呼び出し, step: 1);
        var tested = new SequenceParser<char, char>(子パーサー(1), 子パーサー(2));
        return (tested, exception, 呼び出し);
    }

    /// <summary>二つの派生文字パーサーを定義順に一度ずつ呼び、それぞれが大文字化した値を返す。</summary>
    [Fact]
    public void 各子の派生処理を一度ずつ呼びその成功値を返します()
    {
        var (tested, first, second) = ArrangeFor各子の派生処理を一度ずつ呼びその成功値を返します();

        var result = tested.Parse(new Cursol("_ab!").GoFoward(1));

        result.Parsed.Should().Be(('A', 'B'));
        result.Cursol.Index.Should().Be(3);
        first.呼び出し回数.Should().Be(1);
        second.呼び出し回数.Should().Be(1);
    }

    /// <summary>大文字化を行う二つの派生文字パーサーを順に組み合わせます。</summary>
    static (SequenceParser<char, char> Tested, UpperCaseCharParser First, UpperCaseCharParser Second) ArrangeFor各子の派生処理を一度ずつ呼びその成功値を返します()
    {
        var first = new UpperCaseCharParser('a');
        var second = new UpperCaseCharParser('b');
        var tested = new SequenceParser<char, char>(first, second);
        return (tested, first, second);
    }
}
