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
        var parser = CallbackCharParser.RecordPositions(呼び出し位置, current => (char.IsLetter(current), current, 1));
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

    /// <summary>二要素の解析結果を保ち、反復の末尾の同じ位置で空白パーサーを一度だけ呼ぶことを確認します。</summary>
    [Fact]
    public void 固定二回の反復は末尾の同じ位置で空白パーサーを一度だけ呼びます()
    {
        var 呼び出し位置 = new List<int>();
        var tested =
            new RepeatParser<char>(new CharParser('a'), min: 2, max: 2)
                .WithWhiteSpace(下線の空白呼び出しを記録する(呼び出し位置));

        var result = tested.Parse(new Cursol("a_a!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'a');
        result.Cursol.Index.Should().Be(3);
        呼び出し位置.Should().Equal(1, 2, 3);
    }

    /// <summary>反復の変換関数が、要素間と末尾の空白の試行をすべて観測できることを確認します。</summary>
    [Fact]
    public void 固定二回の反復は結果を変換する前に末尾の空白まで読み飛ばします()
    {
        var 空白の呼び出し位置 = new List<int>();
        var tested =
            ParserConverter.Create(
                new RepeatParser<char>(new CharParser('a'), min: 2, max: 2),
                _ => 空白の呼び出し位置.Count)
                .WithWhiteSpace(下線の空白呼び出しを記録する(空白の呼び出し位置));

        var result = tested.Parse(new Cursol("a_a_!"));

        result.IsSuccess.Should().BeTrue();
        result.Cursol.Index.Should().Be(4);
        result.Parsed.Should().Be(4);
    }

    /// <summary>最後の要素を含め、各要素のシーケンス内部と要素間の空白を読み飛ばします。</summary>
    [Fact]
    public void 複合要素を二回繰り返すと最後の要素の内部でも空白を読み飛ばします()
    {
        var item = SequenceParser.Create(new CharParser('a'), new CharParser('b'));
        var tested =
            new RepeatParser<(char, char)>(item, min: 2, max: 2)
                .WithWhiteSpace(new CharParser('_'));

        var result = tested.Parse(new Cursol("a_b_a_b!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal(('a', 'b'), ('a', 'b'));
        result.Cursol.Index.Should().Be(7);
    }

    /// <summary>要素自身の後置空白を使い、親の空白規則は反復全体の成功後にだけ呼びます。</summary>
    [Fact]
    public void 要素に後置空白を明示すると親の空白規則は反復全体の成功後にだけ呼ばれます()
    {
        var 親の空白の呼び出し位置 = new List<int>();
        var item = new CharParser('a').WithWhiteSpace(new CharParser('-'));
        var tested =
            new RepeatParser<char>(item, min: 2, max: 2)
                .WithWhiteSpace(下線の空白呼び出しを記録する(親の空白の呼び出し位置));

        var result = tested.Parse(new Cursol("a-a-_!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'a');
        result.Cursol.Index.Should().Be(5);
        親の空白の呼び出し位置.Should().Equal(4, 5);
    }

    /// <summary>二回必要な反復が一回で途切れた場合、子が進んでいても反復の開始位置で失敗する。</summary>
    [Fact]
    public void 最小回数に届かなければ失敗して反復の開始位置に戻ります()
    {
        var tested =
            new RepeatParser<char>(
                new CallbackCharParser((current, _) => (current == 'a', current, 1)),
                min: 2,
                max: 3);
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
        var parser =
            new CallbackCharParser((current, _) =>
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
        var tested =
            new RepeatParser<char>(
                new CallbackCharParser((current, _) => (char.IsLetter(current), current, 1)),
                min: 2,
                max: null);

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
        var tested =
            new RepeatParser<char>(
                new CallbackCharParser((current, _) => (true, current, 0)),
                min: 1,
                max: 1);

        var parse = () => tested.Parse(new Cursol("a"));

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>子が入力を消費しない場合、親の空白は反復の進捗として扱われません。</summary>
    [Fact]
    public void 親の空白で子の無消費成功を補うことはできません()
    {
        var tested =
            new RepeatParser<string>(new WordParser(""), min: 1, max: 1)
                .WithWhiteSpace(new CharParser('_'));

        var parse = () => tested.Parse(new Cursol("_!"));

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>複合要素内で消費した親の空白は反復の進捗として扱われません。</summary>
    [Fact]
    public void 複合要素が親から継承した空白だけを消費したら例外を投げます()
    {
        var item = 空の単語の組み合わせ();
        var tested =
            new RepeatParser<(string, string)>(item, min: 1, max: 1)
                .WithWhiteSpace(new CharParser('_'));

        var parse = () => tested.Parse(new Cursol("_!"));

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>要素が明示した規則による消費は、その規則を親でも指定した場合に進捗として扱われます。</summary>
    [Fact]
    public void 子が明示した空白を消費すると反復が進みます()
    {
        var whiteSpace = new CharParser('_');
        var item = 空の単語の組み合わせ().WithWhiteSpace(whiteSpace);
        var tested = new RepeatParser<(string, string)>(item, min: 1, max: 1).WithWhiteSpace(whiteSpace);
        var start = new Cursol("_!");

        var result = tested.Parse(start);

        result.Parsed.Should().Equal(("", ""));
        result.Cursol.Should().Be(start.GoFoward(1));
    }

    /// <summary>次の同じ文字を継承空白として読んでも、単語として読んだ下線は進捗になります。</summary>
    [Fact]
    public void 空白と同じ文字を字句として読むと反復が進みます()
    {
        var item = SequenceParser.Create(new WordParser("_"), new WordParser(""));
        var tested = new RepeatParser<(string, string)>(item, min: 1, max: 1).WithWhiteSpace(new CharParser('_'));
        var start = new Cursol("__!");

        var result = tested.Parse(start);

        result.Parsed.Should().Equal(("_", ""));
        result.Cursol.Should().Be(start.GoFoward(2));
    }

    /// <summary>空白付きの入口でも、派生型の解析を一度呼んで、その終了位置から空白を読み飛ばします。</summary>
    [Fact]
    public void 空白規則を指定しても派生パーサーの結果と後置空白を適用します()
    {
        var parser = new FixedValuesRepeatParser();
        var tested = parser.WithWhiteSpace(new CharParser('_'));
        var start = new Cursol("aa_!");

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('A', 'B');
        result.Cursol.Should().Be(start.GoFoward(3));
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>二つの空の単語を続けて読む要素を作ります。</summary>
    static SequenceParser<string, string> 空の単語の組み合わせ()
        => SequenceParser.Create(new WordParser(""), new WordParser(""));

    /// <summary>下線を空白として読み、空白パーサーを呼んだ位置を記録します。</summary>
    static CallbackCharParser 下線の空白呼び出しを記録する(List<int> 呼び出し位置)
        => CallbackCharParser.RecordPositions(
            呼び出し位置,
            current => current == '_' ? (true, current, 1) : (false, current, 0));

    /// <summary>二文字を消費し、基底の反復では得られない値を返す派生パーサーです。</summary>
    sealed class FixedValuesRepeatParser() : RepeatParser<char>(new CharParser('a'), min: 2, max: 2)
    {
        /// <summary>派生型の解析処理に到達した回数。</summary>
        internal int 呼び出し回数 { get; private set; }

        /// <summary>派生型が呼ばれたことを、結果の値と呼び出し回数から確認できるようにします。</summary>
        /// <inheritdoc/>
        protected override bool TryParseCore(Cursol start, out Cursol next, out IEnumerable<char> parsed)
        {
            呼び出し回数++;
            next = start.GoFoward(2);
            parsed = ['A', 'B'];
            return true;
        }
    }
}
