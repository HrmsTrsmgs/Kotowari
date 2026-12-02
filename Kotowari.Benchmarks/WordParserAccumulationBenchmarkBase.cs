using BenchmarkDotNet.Attributes;
using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>語・入力・照合条件を固定し、文字列を組み立てる方式の時間と割り当てを比較します。</summary>
/// <remarks>各計時には、同じ配列からのパーサー取得、カーソル生成に伴う入力状態の割り当て、Parseの呼び出しを含みます。カーソルを使い回す測定とは条件が異なります。</remarks>
public abstract class WordParserAccumulationBenchmarkBase
{
    /// <summary>収集方式の列挙値で参照する候補。すべて同じ語・大文字小文字の扱いで準備する。</summary>
    WordParserAccumulationParser[] parsers = [];
    /// <summary>各候補の呼び出しで新しいカーソルに渡す同一の入力。</summary>
    string text = "";

    /// <summary>測定する語と、照合を成功させるか、どの文字で失敗させるかを選びます。</summary>
    public abstract WordParserAccumulationCase Case { get; set; }

    /// <summary>全方式の候補を準備し、各候補の成否・停止位置・成功値を計時前に期待値と照合します。</summary>
    /// <exception cref="InvalidOperationException">候補の解析結果が測定ケースの期待値と一致しない場合。</exception>
    [GlobalSetup]
    public void Setup()
    {
        var (word, text, succeeds) = WordParserAccumulationInputs.Get(Case);
        this.text = text;
        var cursol = new Cursol(text);
        parsers =
            [.. Enum.GetValues<WordParserAccumulationStrategy>()
                .Select(it => WordParserAccumulationCandidates.Create(it, word, true))];

        var expected = succeeds ? cursol.GoFoward(word.Length) : cursol;
        foreach (var parser in parsers)
        {
            var result = parser.Parse(cursol);
            if (result.IsSuccess != succeeds || result.Cursol != expected
                || (succeeds && result.Parsed != word))
            {
                throw new InvalidOperationException($"{parser.GetType().Name}: {Case} の解析結果が一致しません。");
            }
        }
    }

    /// <summary>初期容量を指定せずリストを伸ばす方式で入力を解析します。方式間比較の基準です。</summary>
    /// <returns>現在のケースでの成否、停止位置および成功時の文字列。</returns>
    [Benchmark(Baseline = true)]
    public ParseResult<string> List()
        => parsers[(int)WordParserAccumulationStrategy.List].Parse(new Cursol(text));

    /// <summary>リストの初期容量を語長にする方式で入力を解析します。</summary>
    /// <returns>現在のケースでの成否、停止位置および成功時の文字列。</returns>
    [Benchmark]
    public ParseResult<string> ListCapacity()
        => parsers[(int)WordParserAccumulationStrategy.ListCapacity].Parse(new Cursol(text));

    /// <summary>既定容量のStringBuilderへ追記する方式で入力を解析します。</summary>
    /// <returns>現在のケースでの成否、停止位置および成功時の文字列。</returns>
    [Benchmark]
    public ParseResult<string> StringBuilder()
        => parsers[(int)WordParserAccumulationStrategy.StringBuilder].Parse(new Cursol(text));

    /// <summary>StringBuilderの初期容量を語長にする方式で入力を解析します。</summary>
    /// <returns>現在のケースでの成否、停止位置および成功時の文字列。</returns>
    [Benchmark]
    public ParseResult<string> StringBuilderCapacity()
        => parsers[(int)WordParserAccumulationStrategy.StringBuilderCapacity].Parse(new Cursol(text));

    /// <summary>固定長配列を先に確保する方式で入力を解析します。</summary>
    /// <returns>現在のケースでの成否、停止位置および成功時の文字列。</returns>
    [Benchmark]
    public ParseResult<string> Array()
        => parsers[(int)WordParserAccumulationStrategy.Array].Parse(new Cursol(text));

    /// <summary>最初の一致で固定長配列を確保する方式で入力を解析します。</summary>
    /// <returns>現在のケースでの成否、停止位置および成功時の文字列。</returns>
    [Benchmark]
    public ParseResult<string> DeferredArray()
        => parsers[(int)WordParserAccumulationStrategy.DeferredArray].Parse(new Cursol(text));

    /// <summary>短い語にスタック領域、長い語に配列を使う方式で入力を解析します。</summary>
    /// <returns>現在のケースでの成否、停止位置および成功時の文字列。</returns>
    [Benchmark]
    public ParseResult<string> StackBuffer()
        => parsers[(int)WordParserAccumulationStrategy.StackBuffer].Parse(new Cursol(text));
}
