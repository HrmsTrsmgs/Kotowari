using BenchmarkDotNet.Attributes;
using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>製品のWordParserを再利用する場合と、解析ごとに構築する場合を比較します。</summary>
/// <remarks>両方式とも毎回新しいカーソルを作るため、その入力状態の割り当ても計時対象です。</remarks>
[MemoryDiagnoser]
public class WordParserBenchmarks
{
    /// <summary>両方式で照合する語。成功時に消費する文字数の基準にもする。</summary>
    const string Word = "false";
    /// <summary>再利用する側の候補。計時前に、大文字と小文字を区別しない設定で一度だけ構築する。</summary>
    readonly WordParser wordParser = new(Word, true);

    /// <summary>後続のコンマを含む入力。成功・先頭不一致・末尾不一致を別々に測ります。</summary>
    [Params("false,", "0,", "falsX,")]
    public string Text { get; set; } = "";

    /// <summary>入力に対応する成否、消費文字数、成功時の語を計時前に確認します。</summary>
    /// <exception cref="InvalidOperationException">指定した入力に対して期待する結果が得られなかった場合。</exception>
    [GlobalSetup]
    public void Setup()
    {
        var cursol = new Cursol(Text);
        var result = wordParser.Parse(cursol);
        var succeeds = Text == "false,";
        if (result.IsSuccess != succeeds
            || result.Cursol.Index != (succeeds ? Word.Length : 0)
            || (succeeds && result.Parsed != Word))
        {
            throw new InvalidOperationException("WordParserの測定入力を解析できませんでした。");
        }
    }

    /// <summary>構築済みのパーサーで新しいカーソルから語を解析します。</summary>
    /// <returns>成否と停止位置、成功時に照合した語。</returns>
    [Benchmark]
    public ParseResult<string> ParseReused()
        => wordParser.Parse(new Cursol(Text));

    /// <summary>パーサーの構築と新しいカーソルからの解析を一回分として測ります。</summary>
    /// <returns>成否と停止位置、成功時に照合した語。</returns>
    [Benchmark]
    public ParseResult<string> ConstructAndParse()
        => new WordParser(Word, true).Parse(new Cursol(Text));
}
