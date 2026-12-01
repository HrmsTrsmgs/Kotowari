using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>零回以上の反復で返す列、終了位置、派生パーサーや例外の扱いを検証する。</summary>
public class ZeroOrMoreParserのテスト
{
    /// <summary>子の成功値が null でも列から落とさず、続く成功値と順に返す。</summary>
    [Fact]
    public void 子のnull成功値を列に保持します()
    {
        var tested = new ZeroOrMoreParser<string?>(
            new ParserConverter<char, string?>(
                new ConditionalCharParser(char.IsLetter), it => it == 'a' ? null : it.ToString()));

        var result = tested.Parse(new Cursol("ab!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal(null, "b");
        result.Cursol.Index.Should().Be(2);
    }

    /// <summary>子が位置を進めずに成功すると、反復を打ち切って InvalidOperationException を投げる。</summary>
    [Fact]
    public void 要素が入力を消費せず成功したら例外を投げます()
    {
        var attempts = 0;
        var tested = new ZeroOrMoreParser<char>(new CallbackCharParser((_, _) =>
            ++attempts == 1
                ? (true, 'a', 0)
                : throw new NotSupportedException("反復が停止しませんでした")));
        var parse = () => tested.Parse(new Cursol("a"));

        parse.Should().Throw<InvalidOperationException>();
    }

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
        var text = new string(
            [.. from index in Enumerable.Range(0, length) select "abあ"[index % 3]]);
        var tested = new ZeroOrMoreParser<char>(
            new OrParser<char>(new CharParser('a'), new CharParser('b'), new CharParser('あ')));

        var result = tested.Parse(new Cursol(text + "!"));
        tested.Parse(new Cursol(new string('b', length) + "!"));

        result.Parsed.Should().Equal(text);
        result.Cursol.Index.Should().Be(text.Length);
        result.Cursol.Current.Should().Be('!');
        result.Parsed.Should().Equal(text);
    }

    /// <summary>文字列要素の結果を繰り返し列挙しても、後で解析した別の値列は混入しない。</summary>
    [Fact]
    public void 参照型の列も解析後に繰り返し列挙でき別の解析結果と混ざりません()
    {
        var tested = new ZeroOrMoreParser<string>(
            new ParserConverter<char, string>(
                new ConditionalCharParser(char.IsLetter),
                it => it.ToString()));
        var text = string.Concat(Enumerable.Repeat("abあ", 100));

        var result = tested.Parse(new Cursol(text + "!"));
        tested.Parse(new Cursol(new string('z', text.Length) + "!"));

        result.Parsed.Should().Equal(from character in text select character.ToString());
        result.Parsed.Should().Equal(from character in text select character.ToString());
    }

    /// <summary>長い反復の途中で投げた例外がそのまま伝わり、再利用時には全要素を読める。</summary>
    [Fact]
    public void 長い列の途中の例外を伝播し同じパーサーで再解析できます()
    {
        var exception = new InvalidOperationException();
        var 例外を発生させる = true;
        var tested = new ZeroOrMoreParser<char>(new CallbackCharParser((current, index) =>
        {
            if (例外を発生させる && index == 65)
            {
                throw exception;
            }

            return (current == 'a', current, 1);
        }));
        var text = new string('a', 100);
        Action parse = () => tested.Parse(new Cursol(text + "!"));

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
        例外を発生させる = false;

        tested.Parse(new Cursol(text + "!")).Parsed.Should().Equal(text);
    }

    /// <summary>最初の文字が一致しなくても、零回の反復として成功する。</summary>
    [Fact]
    public void 一つ目の要素のパースに失敗しても成功です()
    {
        var tested = new ZeroOrMoreParser<char>(new CharParser('a'));

        tested.Parse(new Cursol("b")).IsSuccess.Should().BeTrue();
    }

    /// <summary>最初の文字が消費なしで失敗すれば、結果の位置は先頭にとどまる。</summary>
    [Fact]
    public void 一つ目の要素のパースに失敗したらカーソルは進みません()
    {
        var tested = new ZeroOrMoreParser<char>(new CharParser('a'));

        var cursol = tested.Parse(new Cursol("b")).Cursol;

        cursol.Index.Should().Be(0);
    }

    /// <summary>一度も一致しなければ、反復の成功値は空列になる。</summary>
    [Fact]
    public void 一つ目の要素のパースに失敗したら結果は空です()
    {
        var tested = new ZeroOrMoreParser<char>(new CharParser('a'));

        tested.Parse(new Cursol("b")).Parsed.Should().BeEmpty();
    }

    /// <summary>一文字だけが一致する入力でも、反復に成功する。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したら成功です()
    {
        var tested = new ZeroOrMoreParser<char>(new CharParser('a'));

        tested.Parse(new Cursol("a")).IsSuccess.Should().BeTrue();
    }

    /// <summary>一致した一文字の直後が結果のカーソル位置になる。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したらカーソルは進みます()
    {
        var tested = new ZeroOrMoreParser<char>(new CharParser('a'));

        var cursol = tested.Parse(new Cursol("a")).Cursol;

        cursol.Index.Should().Be("a".Length);
    }

    /// <summary>一文字の入力で子が一度成功したら、結果列にはその文字だけが入る。</summary>
    [Fact]
    public void 一つ目の要素のパースに成功したら一つ目の要素のみが得られます()
    {
        var tested = new ZeroOrMoreParser<char>(new CharParser('a'));

        var parsed = tested.Parse(new Cursol("a")).Parsed;

        parsed.Should().ContainSingle();
        parsed.ElementAt(0).Should().Be('a');
    }

    /// <summary>二文字続けて一致すれば、結果の位置は二文字の直後になる。</summary>
    [Fact]
    public void 二つ目の要素のパースに成功したら二つ分カーソルは進みます()
    {
        var tested = new ZeroOrMoreParser<char>(new CharParser('a'));

        var cursol = tested.Parse(new Cursol("aa")).Cursol;

        cursol.Index.Should().Be("aa".Length);
    }

    /// <summary>入力 aa の二回の成功を、結果列の別々の要素として取得できる。</summary>
    [Fact]
    public void 二つ目の要素のパースに成功したら二つ目の要素もパースされます()
    {
        var tested = new ZeroOrMoreParser<char>(new CharParser('a'));

        var parsed = tested.Parse(new Cursol("aa")).Parsed;

        parsed.Count().Should().Be(2);
        parsed.ElementAt(0).Should().Be('a');
        parsed.ElementAt(1).Should().Be('a');
    }

    /// <summary>子の派生型が返す変換済みの文字を保持し、次の試行で失敗時にも進んだ分を消費する。</summary>
    [Fact]
    public void 外部派生パーサーの成功値と失敗時の消費位置を引き継ぎます()
    {
        var 呼び出し位置 = new List<int>();
        var tested = new ZeroOrMoreParser<char>(new CallbackCharParser((current, index) =>
        {
            呼び出し位置.Add(index);
            return (current == 'a', 'A', 1);
        }));

        var parsed = tested.Parse(new Cursol("a!"));

        parsed.IsSuccess.Should().BeTrue();
        parsed.Parsed.Should().Equal('A');
        parsed.Cursol.Index.Should().Be(2);
        呼び出し位置.Should().Equal(0, 1);
    }

    /// <summary>子の派生型が投げた例外を、反復の終了とみなさず同じ例外として伝える。</summary>
    [Fact]
    public void 外部派生パーサーの例外をそのまま伝播します()
    {
        var exception = new InvalidOperationException();
        var tested = new ZeroOrMoreParser<char>(new CallbackCharParser((_, _) => throw exception));

        Action parse = () => tested.Parse(new Cursol("a"));

        parse.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
    }

    /// <summary>選択経由でも反復パーサーの上書きを一度呼び、収集した両方の文字が大文字になる。</summary>
    [Fact]
    public void 組み合わせから呼んでも派生反復パーサーの処理と基底実装を使います()
    {
        var parser = new UpperCaseZeroOrMoreParser();
        var tested = new OrParser<IEnumerable<char>>(parser);

        var result = tested.Parse(new Cursol("aa!"));

        result.Parsed.Should().Equal('A', 'A');
        result.Cursol.Index.Should().Be(2);
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>シーケンス末尾でも派生反復パーサーの処理を保持します。</summary>
    [Fact]
    public void シーケンス末尾の親空白設定でも派生反復パーサーの処理を使います()
    {
        var parser = new UpperCaseZeroOrMoreParser();
        var tested = new SequenceParser<char, IEnumerable<char>>(new CharParser('!'), parser)
            .WithWhiteSpace(new CharParser(' '));

        var result = tested.Parse(new Cursol("! aa"));

        result.Parsed.Item2.Should().Equal('A', 'A');
        result.Cursol.Index.Should().Be(4);
        parser.呼び出し回数.Should().Be(1);
    }
}
