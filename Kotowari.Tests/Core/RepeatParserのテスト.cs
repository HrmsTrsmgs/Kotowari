using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>回数指定の反復の上下限、失敗時の位置、無進捗の検出を検証する。</summary>
public class RepeatParserのテスト
{
    /// <summary>三回指定では三番目までの成功値だけを順に集め、四番目の文字を次のパーサーに残す。</summary>
    [Fact]
    public void 固定三回で成功値を順に返し四回目を呼ばず残りを後続に渡します()
    {
        var 呼び出し位置 = new List<int>();
        var parser = new CallbackCharParser((current, index) =>
        {
            呼び出し位置.Add(index);
            return (char.IsLetter(current), current, 1);
        });
        var tested = new RepeatParser<char>(parser, min: 3, max: 3);

        var result = tested.Parse(new Cursol("abcd!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'b', 'c');
        呼び出し位置.Should().Equal(0, 1, 2);
        new CharParser('d').Parse(result.Cursol).IsSuccess.Should().BeTrue();
    }

    /// <summary>二回の反復を指定したとき、要素間の空白を読み飛ばして両方の文字を読み、入力の末尾に達することを確認します。</summary>
    [Fact]
    public void 固定二回の反復で要素間の空白を読み飛ばして二つの文字を返します()
    {
        var tested =
            new RepeatParser<char>(new CharParser('a'), min: 2, max: 2)
                .WithWhiteSpace(new CharParser(' '));

        var result = tested.Parse(new Cursol("a a"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'a');
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>二回必要な反復が一回で途切れた場合、子が進んでいても反復の開始位置で失敗する。</summary>
    [Fact]
    public void 最小回数に届かなければ失敗して反復の開始位置に戻ります()
    {
        var tested = new RepeatParser<char>(
            new CallbackCharParser((current, _) => (current == 'a', current, 1)),
            min: 2, max: 3);
        var start = new Cursol("#a!b").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(start);
    }

    /// <summary>負の最小回数を指定した構築は ArgumentOutOfRangeException になる。</summary>
    [Fact]
    public void 最小回数が負の場合は生成時に例外を投げます()
    {
        var create = () => new RepeatParser<char>(new CharParser('a'), min: -1, max: null);

        create.Should().Throw<ArgumentOutOfRangeException>();
    }

    /// <summary>最大回数が最小回数を下回る構築は ArgumentOutOfRangeException になる。</summary>
    [Fact]
    public void 最大回数が最小回数より小さい場合は生成時に例外を投げます()
    {
        var create = () => new RepeatParser<char>(new CharParser('a'), min: 2, max: 1);

        create.Should().Throw<ArgumentOutOfRangeException>();
    }

    /// <summary>上下限がともに0なら子を呼ばず、空列と開始カーソルを返す。</summary>
    [Fact]
    public void 固定零回は子を呼ばず空の列で成功して開始位置を返します()
    {
        var 呼び出し回数 = 0;
        var parser = new CallbackCharParser((current, _) =>
        {
            呼び出し回数++;
            return (current == 'a', current, 1);
        });
        var tested = new RepeatParser<char>(parser, min: 0, max: 0);
        var start = new Cursol("#a!").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeEmpty();
        result.Cursol.Should().Be(start);
        呼び出し回数.Should().Be(0);
    }

    /// <summary>上限なしで最小回数を満たした後は、成功値だけを返し、失敗した子が移動した位置を引き継ぐ。</summary>
    [Fact]
    public void 上限なしは最小回数を超えて成功値を順に集め子が失敗した位置を返します()
    {
        var tested = new RepeatParser<char>(
            new CallbackCharParser((current, _) => (char.IsLetter(current), current, 1)),
            min: 2, max: null);

        var result = tested.Parse(new Cursol("abc!x"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'b', 'c');
        result.Cursol.Current.Should().Be('x');
    }

    /// <summary>二回以上四回以下の指定では五文字読める入力でも四文字で止め、五文字目を残す。</summary>
    [Fact]
    public void 最小回数を超えて上限まで成功値を集め残りを後続に渡します()
    {
        var tested = new RepeatParser<char>(new ConditionalCharParser(char.IsLetter), min: 2, max: 4);

        var result = tested.Parse(new Cursol("abcde"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'b', 'c', 'd');
        result.Cursol.Current.Should().Be('e');
    }

    /// <summary>固定一回であっても、子が位置を進めず成功したら InvalidOperationException を投げる。</summary>
    [Fact]
    public void 固定一回でも子が入力を消費せず成功したら例外を投げます()
    {
        var tested = new RepeatParser<char>(
            new CallbackCharParser((current, _) => (true, current, 0)),
            min: 1, max: 1);

        var parse = () => tested.Parse(new Cursol("a"));

        parse.Should().Throw<InvalidOperationException>();
    }
}
