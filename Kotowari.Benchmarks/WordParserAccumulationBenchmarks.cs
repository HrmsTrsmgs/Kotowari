using BenchmarkDotNet.Attributes;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>5文字の「false」を使い、成功時と失敗位置による文字収集コストを比較します。</summary>
[MemoryDiagnoser]
public class WordParserAccumulationBenchmarks : WordParserAccumulationBenchmarkBase
{
    /// <summary>「false」の成功・先頭不一致・末尾不一致のうち計時する条件。</summary>
    [Params(WordParserAccumulationCase.False5Success,
        WordParserAccumulationCase.False5FirstFailure, WordParserAccumulationCase.False5LastFailure)]
    public override WordParserAccumulationCase Case { get; set; }
}
