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
        var tested = SequenceParser.Create(
            ParserConverter.Create<string?, char>(new CharParser('a'), _ => null),
            ParserConverter.Create<int?, char>(new CharParser('b'), _ => null));

        var result = tested.Parse(new Cursol("ab!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Be(((string?)null, (int?)null));
        result.Cursol.Index.Should().Be(2);
    }

    /// <summary>選択を介して派生シーケンスを呼んでも、基底の二文字の照合と結果の大文字化が働く。</summary>
    [Fact]
    public void 組み合わせから呼んでも派生シーケンスの処理と基底実装を使います()
    {
        var parser = new UpperCaseSequenceParser();
        var tested = new OrParser<(char, char)>(parser);

        var result = tested.Parse(new Cursol("ab!"));

        result.Parsed.Should().Be(('A', 'B'));
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>後置空白を設定した派生シーケンスでも、上書きによる大文字化は失われない。</summary>
    [Fact]
    public void 空白規則を指定しても派生シーケンスの解析を使います()
    {
        var tested = new UpperCaseSequenceParser().WithWhiteSpace(new CharParser(' '));

        tested.Parse(new Cursol("ab!")).Parsed.Should().Be(('A', 'B'));
    }

    /// <summary>半角スペースを親の後置空白規則に指定した2語のシーケンスを作る。</summary>
    static Parser<(string, string)> Tested
        => SequenceParser.Create(new WordParser("public"), new WordParser("static"))
            .WithWhiteSpace(new CharParser(' '));

    /// <summary>空白区切りの public static を定義順の二要素として返し、入力末尾まで消費する。</summary>
    [Fact]
    public void 親に指定した空白規則で二つの単語を読み込み末尾まで進みます()
    {
        var result = Tested.Parse(new Cursol("public static"));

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
        Tested.Parse(new Cursol(入力)).IsSuccess.Should().BeFalse();
    }

    /// <summary>子が一文字進んで失敗しても文書途中の開始位置に戻し、失敗した子より先を呼ばない。</summary>
    /// <param name="失敗箇所">失敗を返す子の順番（1始まり）。</param>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void 子が消費して失敗しても開始位置に戻り後続は呼びません(int 失敗箇所)
    {
        var 呼び出し = new List<(int 順番, int 位置)>();
        CallbackCharParser 子パーサー(int 順番)
            => new((current, index) =>
            {
                呼び出し.Add((順番, index));
                return (順番 != 失敗箇所, current, 1);
            });
        var tested = new SequenceParser<char, char>(子パーサー(1), 子パーサー(2));
        var start = new Cursol("_ab!").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(start);
        呼び出し.Should().Equal(from it in Enumerable.Range(1, 失敗箇所) select (it, it));
    }

    /// <summary>最初または二番目の子が投げた例外をそのまま伝え、それ以降の子には到達しない。</summary>
    /// <param name="例外箇所">例外を投げる子の順番（1始まり）。</param>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void 子の例外をそのまま伝播し後続は呼びません(int 例外箇所)
    {
        var exception = new InvalidOperationException();
        var 呼び出し = new List<int>();
        CallbackCharParser 子パーサー(int 順番)
            => new((current, _) =>
            {
                呼び出し.Add(順番);
                if (順番 == 例外箇所) throw exception;
                return (true, current, 1);
            });
        var tested = new SequenceParser<char, char>(子パーサー(1), 子パーサー(2));

        var parse = () => tested.Parse(new Cursol("ab!"));

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
        呼び出し.Should().Equal(Enumerable.Range(1, 例外箇所));
    }

    /// <summary>二つの派生文字パーサーを定義順に一度ずつ呼び、それぞれが大文字化した値を返す。</summary>
    [Fact]
    public void 各子の派生処理を一度ずつ呼びその成功値を返します()
    {
        var first = new UpperCaseCharParser();
        var second = new UpperCaseCharParser();
        var tested = new SequenceParser<char, char>(first, second);

        var result = tested.Parse(new Cursol("_aa!").GoFoward(1));

        result.Parsed.Should().Be(('A', 'A'));
        result.Cursol.Index.Should().Be(3);
        first.呼び出し回数.Should().Be(1);
        second.呼び出し回数.Should().Be(1);
    }
}
