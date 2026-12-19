using AwesomeAssertions;
using Marimo.Kotowari.Core;
using Xunit;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>回数指定の反復の上下限、失敗時の位置、無進捗の検出を検証する。</summary>
public class RepeatParserのテスト
{
    /// <summary>各要素が a を一文字読む既定の子。</summary>
    readonly CharParser letterA = new('a');

    /// <summary>下線を読み飛ばすテストで共用する空白規則。</summary>
    readonly CharParser underscore = new('_');

    /// <summary>三回指定では三番目までの成功値だけを順に集め、四番目の文字を次のパーサーに残す。</summary>
    [Fact]
    public void 固定三回で成功値を順に返し四回目を呼ばず残りを後続に渡します()
    {
        var (tested, 呼び出し位置) = ArrangeFor固定三回で成功値を順に返し四回目を呼ばず残りを後続に渡します(count: 3);

        var result = tested.Parse(new Cursol("abcd!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'b', 'c');
        呼び出し位置.Should().Equal(0, 1, 2);
        new CharParser('d').Parse(result.Cursol).IsSuccess.Should().BeTrue();
    }

    /// <summary>文字を読み、子の呼び出し位置を記録する固定回数の反復を用意します。</summary>
    /// <param name="count">反復に指定する固定回数。</param>
    static (RepeatParser<char> Tested, List<int> Positions) ArrangeFor固定三回で成功値を順に返し四回目を呼ばず残りを後続に渡します(int count)
    {
        var 呼び出し位置 = new List<int>();
        var parser = CallbackCharParser.RecordPositions(呼び出し位置, current => (char.IsLetter(current), current, 1));
        var tested = ArrangeFixedRepeat(parser, count);
        return (tested, 呼び出し位置);
    }

    /// <summary>二回の反復を指定したとき、要素間の空白を読み飛ばして両方の文字を読み、入力の末尾に達することを確認します。</summary>
    [Fact]
    public void 固定二回の反復で要素間の空白を読み飛ばして二つの文字を返します()
    {
        var tested = ArrangeFixedRepeat(letterA, count: 2).WithWhiteSpace(new CharParser(' '));

        var result = tested.Parse(new Cursol("a a"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'a');
        result.Cursol.Index.Should().Be(3);
    }

    /// <summary>二要素の解析結果を保ち、反復の末尾の同じ位置で空白パーサーを一度だけ呼ぶことを確認します。</summary>
    [Fact]
    public void 固定二回の反復は末尾の同じ位置で空白パーサーを一度だけ呼びます()
    {
        var (tested, 呼び出し位置) = ArrangeFor固定二回の反復は末尾の同じ位置で空白パーサーを一度だけ呼びます(count: 2);

        var result = tested.Parse(new Cursol("a_a!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'a');
        result.Cursol.Index.Should().Be(3);
        呼び出し位置.Should().Equal(1, 2, 3);
    }

    /// <summary>固定回数の反復を用意し、空白規則の各呼び出し位置を記録します。</summary>
    /// <param name="count">反復に指定する固定回数。</param>
    static (Parser<IEnumerable<char>> Tested, List<int> Positions) ArrangeFor固定二回の反復は末尾の同じ位置で空白パーサーを一度だけ呼びます(int count)
    {
        var 呼び出し位置 = new List<int>();
        var tested =
            ArrangeFixedRepeat(new CharParser('a'), count)
                .WithWhiteSpace(ArrangeRecordingUnderscoreSpace(呼び出し位置));
        return (tested, 呼び出し位置);
    }

    /// <summary>反復の変換関数が、要素間と末尾の空白の試行をすべて観測できることを確認します。</summary>
    [Fact]
    public void 固定二回の反復は結果を変換する前に末尾の空白まで読み飛ばします()
    {
        var tested = ArrangeFor固定二回の反復は結果を変換する前に末尾の空白まで読み飛ばします(count: 2);

        var result = tested.Parse(new Cursol("a_a_!"));

        result.IsSuccess.Should().BeTrue();
        result.Cursol.Index.Should().Be(4);
        result.Parsed.Should().Be(4);
    }

    /// <summary>固定回数の反復を、変換時点までの空白規則の呼び出し数へ変換します。</summary>
    /// <param name="count">反復に指定する固定回数。</param>
    static Parser<int> ArrangeFor固定二回の反復は結果を変換する前に末尾の空白まで読み飛ばします(int count)
    {
        var 空白の呼び出し位置 = new List<int>();
        var tested =
            ParserConverter.Create(
                ArrangeFixedRepeat(new CharParser('a'), count),
                _ => 空白の呼び出し位置.Count)
                .WithWhiteSpace(ArrangeRecordingUnderscoreSpace(空白の呼び出し位置));
        return tested;
    }

    /// <summary>最後の要素を含め、各要素のシーケンス内部と要素間の空白を読み飛ばします。</summary>
    [Fact]
    public void 複合要素を二回繰り返すと最後の要素の内部でも空白を読み飛ばします()
    {
        var tested = ArrangeFor複合要素を二回繰り返すと最後の要素の内部でも空白を読み飛ばします(count: 2)
            .WithWhiteSpace(underscore);

        var result = tested.Parse(new Cursol("a_b_a_b!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal(('a', 'b'), ('a', 'b'));
        result.Cursol.Index.Should().Be(7);
    }

    /// <summary>a と b を一つの要素として読む固定回数の反復を作ります。</summary>
    /// <param name="count">複合要素を繰り返す固定回数。</param>
    RepeatParser<(char, char)> ArrangeFor複合要素を二回繰り返すと最後の要素の内部でも空白を読み飛ばします(int count)
        => ArrangeFixedRepeat(SequenceParser.Create(letterA, new CharParser('b')), count);

    /// <summary>要素自身の後置空白を使い、親の空白規則は反復全体の成功後にだけ呼びます。</summary>
    [Fact]
    public void 要素に後置空白を明示すると親の空白規則は反復全体の成功後にだけ呼ばれます()
    {
        var (tested, 親の空白の呼び出し位置) = ArrangeFor要素に後置空白を明示すると親の空白規則は反復全体の成功後にだけ呼ばれます(childSpace: '-');

        var result = tested.Parse(new Cursol("a-a-_!"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'a');
        result.Cursol.Index.Should().Be(5);
        親の空白の呼び出し位置.Should().Equal(4, 5);
    }

    /// <summary>子の後置空白と、呼び出し位置を記録する親の空白規則を設定します。</summary>
    /// <param name="childSpace">子にだけ適用する空白文字。</param>
    static (Parser<IEnumerable<char>> Tested, List<int> Positions) ArrangeFor要素に後置空白を明示すると親の空白規則は反復全体の成功後にだけ呼ばれます(char childSpace)
    {
        var 親の空白の呼び出し位置 = new List<int>();
        var item = new CharParser('a').WithWhiteSpace(new CharParser(childSpace));
        var tested =
            new RepeatParser<char>(item, min: 2, max: 2)
                .WithWhiteSpace(ArrangeRecordingUnderscoreSpace(親の空白の呼び出し位置));
        return (tested, 親の空白の呼び出し位置);
    }

    /// <summary>二回必要な反復が一回で途切れた場合、子が進んでいても反復の開始位置で失敗する。</summary>
    [Fact]
    public void 最小回数に届かなければ失敗して反復の開始位置に戻ります()
    {
        var tested = ArrangeFor最小回数に届かなければ失敗して反復の開始位置に戻ります(min: 2, max: 3);
        var start = new Cursol("#a!b").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeFalse();
        result.Cursol.Should().Be(start);
    }

    /// <summary>a だけに一致して、失敗時も一文字消費する子を用意します。</summary>
    /// <param name="min">反復の最小回数。</param>
    /// <param name="max">反復の最大回数。</param>
    static RepeatParser<char> ArrangeFor最小回数に届かなければ失敗して反復の開始位置に戻ります(int min, int? max)
        => new(
            new CallbackCharParser((current, _) => (current == 'a', current, 1)),
            min,
            max);

    /// <summary>負の最小回数を指定した構築は ArgumentOutOfRangeException になる。</summary>
    [Fact]
    public void 最小回数が負の場合は生成時に例外を投げます()
    {
        var create = () => new RepeatParser<char>(letterA, min: -1, max: null);

        create.Should().Throw<ArgumentOutOfRangeException>();
    }

    /// <summary>最大回数が最小回数を下回る構築は ArgumentOutOfRangeException になる。</summary>
    [Fact]
    public void 最大回数が最小回数より小さい場合は生成時に例外を投げます()
    {
        var create = () => new RepeatParser<char>(letterA, min: 2, max: 1);

        create.Should().Throw<ArgumentOutOfRangeException>();
    }

    /// <summary>上下限がともに0なら子を呼ばず、空列と開始カーソルを返す。</summary>
    [Fact]
    public void 固定零回は子を呼ばず空の列で成功して開始位置を返します()
    {
        var (tested, childCalls) = ArrangeFor固定零回は子を呼ばず空の列で成功して開始位置を返します(count: 0);
        var start = new Cursol("#a!").GoFoward(1);

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().BeEmpty();
        result.Cursol.Should().Be(start);
        childCalls().Should().Be(0);
    }

    /// <summary>呼び出した回数を記録する子を持つ固定回数の反復を用意します。</summary>
    /// <param name="count">反復に指定する固定回数。</param>
    static (RepeatParser<char> Tested, Func<int> ChildCalls) ArrangeFor固定零回は子を呼ばず空の列で成功して開始位置を返します(int count)
    {
        var (child, childCalls) = CallbackCharParser.RecordCallCount((current, _) => (current == 'a', current, 1));
        return (new(child, min: count, max: count), childCalls);
    }

    /// <summary>上限なしで最小回数を満たした後は、成功値だけを返し、失敗した子が移動した位置を引き継ぐ。</summary>
    [Fact]
    public void 上限なしは最小回数を超えて成功値を順に集め子が失敗した位置を返します()
    {
        var tested = ArrangeFor上限なしは最小回数を超えて成功値を順に集め子が失敗した位置を返します(min: 2, max: null);

        var result = tested.Parse(new Cursol("abc!x"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'b', 'c');
        result.Cursol.Current.Should().Be('x');
    }

    /// <summary>失敗時にも一文字消費する子を使い、上限のない反復を用意します。</summary>
    /// <param name="min">反復の最小回数。</param>
    /// <param name="max">反復の最大回数。nullなら上限なし。</param>
    static RepeatParser<char> ArrangeFor上限なしは最小回数を超えて成功値を順に集め子が失敗した位置を返します(int min, int? max)
        => new(
            new CallbackCharParser((current, _) => (char.IsLetter(current), current, 1)),
            min,
            max);

    /// <summary>二回以上四回以下の指定では五文字読める入力でも四文字で止め、五文字目を残す。</summary>
    [Fact]
    public void 最小回数を超えて上限まで成功値を集め残りを後続に渡します()
    {
        var tested = ArrangeFor最小回数を超えて上限まで成功値を集め残りを後続に渡します(min: 2, max: 4);

        var result = tested.Parse(new Cursol("abcde"));

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('a', 'b', 'c', 'd');
        result.Cursol.Current.Should().Be('e');
    }

    /// <summary>文字を読む子に最小回数と最大回数を設定します。</summary>
    /// <param name="min">反復の最小回数。</param>
    /// <param name="max">反復の最大回数。</param>
    static RepeatParser<char> ArrangeFor最小回数を超えて上限まで成功値を集め残りを後続に渡します(int min, int max)
        => new(new ConditionalCharParser(char.IsLetter), min, max);

    /// <summary>固定一回であっても、子が位置を進めず成功したら InvalidOperationException を投げる。</summary>
    [Fact]
    public void 固定一回でも子が入力を消費せず成功したら例外を投げます()
    {
        var tested = ArrangeFor固定一回でも子が入力を消費せず成功したら例外を投げます(count: 1);

        var parse = () => tested.Parse(new Cursol("a"));

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>入力を消費せず成功する子を指定した回数だけ繰り返す規則を用意します。</summary>
    /// <param name="count">反復に指定する固定回数。</param>
    static RepeatParser<char> ArrangeFor固定一回でも子が入力を消費せず成功したら例外を投げます(int count)
        => new(
            new CallbackCharParser((current, _) => (true, current, 0)),
            min: count,
            max: count);

    /// <summary>子が入力を消費しない場合、親の空白は反復の進捗として扱われません。</summary>
    [Fact]
    public void 親の空白で子の無消費成功を補うことはできません()
    {
        var tested = ArrangeFor親の空白で子の無消費成功を補うことはできません().WithWhiteSpace(underscore);

        var parse = () => tested.Parse(new Cursol("_!"));

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>入力を消費しない空の単語を一度読む反復を作ります。</summary>
    static RepeatParser<string> ArrangeFor親の空白で子の無消費成功を補うことはできません()
        => ArrangeFixedRepeat(new WordParser(""), count: 1);

    /// <summary>複合要素内で消費した親の空白は反復の進捗として扱われません。</summary>
    [Theory]
    [InlineData(false, "_!")]
    [InlineData(true, "__!")]
    public void 複合要素が親から継承した空白だけを消費したら例外を投げます(bool useConditionalRule, string input)
    {
        var tested = ArrangeFor複合要素が親から継承した空白だけを消費したら例外を投げます(useConditionalRule);

        var parse = () => tested.Parse(new Cursol(input));

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>入力を消費しない複合要素に、指定された種類の空白規則を継承させます。</summary>
    Parser<IEnumerable<(string, string)>> ArrangeFor複合要素が親から継承した空白だけを消費したら例外を投げます(
        bool useConditionalRule)
    {
        Parser<char> whiteSpace = useConditionalRule ? new ConditionalCharParser(it => it == '_') : underscore;
        return ArrangeFixedRepeat(ArrangeSequenceWithEmptyTail(), count: 1).WithWhiteSpace(whiteSpace);
    }

    /// <summary>標準の空白判定でも、継承した空白だけの消費は反復の進捗になりません。</summary>
    [Fact]
    public void 標準の空白条件を継承した空白だけでは反復の進捗になりません()
    {
        var tested = ArrangeFor標準の空白条件を継承した空白だけでは反復の進捗になりません();

        var parse = () => tested.Parse(new Cursol("  !"));

        parse.Should().Throw<InvalidOperationException>();
    }

    /// <summary>空の複合要素を一度反復し、標準の空白規則を継承させます。</summary>
    /// <returns>標準空白を継承させた反復パーサー。</returns>
    static Parser<IEnumerable<(string, string)>> ArrangeFor標準の空白条件を継承した空白だけでは反復の進捗になりません()
        => ArrangeFixedRepeat(ArrangeSequenceWithEmptyTail(), count: 1)
            .WithWhiteSpace(new ConditionalCharParser(char.IsWhiteSpace));

    /// <summary>要素が明示した規則による消費は、その規則を親でも指定した場合に進捗として扱われます。</summary>
    [Fact]
    public void 子が明示した空白を消費すると反復が進みます()
    {
        var item = ArrangeSequenceWithEmptyTail().WithWhiteSpace(underscore);
        var tested = ArrangeFixedRepeat(item, count: 1).WithWhiteSpace(underscore);
        var start = new Cursol("_!");

        var result = tested.Parse(start);

        result.Parsed.Should().Equal(("", ""));
        result.Cursol.Should().Be(start.GoFoward(1));
    }

    /// <summary>次の同じ文字を継承空白として読んでも、単語として読んだ下線は進捗になります。</summary>
    [Fact]
    public void 空白と同じ文字を字句として読むと反復が進みます()
    {
        var item = ArrangeSequenceWithEmptyTail(firstWord: "_");
        var tested = ArrangeFixedRepeat(item, count: 1).WithWhiteSpace(underscore);
        var start = new Cursol("__!");

        var result = tested.Parse(start);

        result.Parsed.Should().Equal(("_", ""));
        result.Cursol.Should().Be(start.GoFoward(2));
    }

    /// <summary>空白付きの入口でも、派生型の解析を一度呼んで、その終了位置から空白を読み飛ばします。</summary>
    [Fact]
    public void 空白規則を指定しても派生パーサーの結果と後置空白を適用します()
    {
        var parser = ArrangeFor空白規則を指定しても派生パーサーの結果と後置空白を適用します();
        var tested = parser.WithWhiteSpace(underscore);
        var start = new Cursol("aa_!");

        var result = tested.Parse(start);

        result.IsSuccess.Should().BeTrue();
        result.Parsed.Should().Equal('A', 'B');
        result.Cursol.Should().Be(start.GoFoward(3));
        parser.呼び出し回数.Should().Be(1);
    }

    /// <summary>空白設定の前に、固定の解析結果を返す派生パーサーを用意します。</summary>
    static FixedValuesRepeatParser ArrangeFor空白規則を指定しても派生パーサーの結果と後置空白を適用します() => new();

    /// <summary>単語を二つ続けて読む要素を作ります。二番目は入力を消費しません。</summary>
    /// <param name="firstWord">最初に照合する単語。既定では入力を消費しません。</param>
    static SequenceParser<string, string> ArrangeSequenceWithEmptyTail(string firstWord = "")
        => SequenceParser.Create(new WordParser(firstWord), new WordParser(""));

    /// <summary>最小回数と最大回数をそろえた反復を作ります。</summary>
    /// <typeparam name="T">子が返す解析値の型。</typeparam>
    /// <param name="item">繰り返す子。</param>
    /// <param name="count">反復に指定する固定回数。</param>
    static RepeatParser<T> ArrangeFixedRepeat<T>(Parser<T> item, int count)
        => new(item, min: count, max: count);

    /// <summary>下線を空白として読み、空白パーサーを呼んだ位置を記録します。</summary>
    static CallbackCharParser ArrangeRecordingUnderscoreSpace(List<int> 呼び出し位置)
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
