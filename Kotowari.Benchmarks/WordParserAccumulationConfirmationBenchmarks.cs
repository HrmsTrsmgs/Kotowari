using BenchmarkDotNet.Attributes;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>4文字・32文字・128文字の語でも各収集方式の結果を比較します。</summary>
[MemoryDiagnoser]
public class WordParserAccumulationConfirmationBenchmarks : WordParserAccumulationBenchmarkBase
{
    /// <summary>追加の語長と、成功・先頭不一致・末尾不一致の組み合わせ。</summary>
    [Params(WordParserAccumulationCase.True4Success,
        WordParserAccumulationCase.True4FirstFailure, WordParserAccumulationCase.True4LastFailure,
        WordParserAccumulationCase.Long32Success,
        WordParserAccumulationCase.Long32FirstFailure, WordParserAccumulationCase.Long32LastFailure,
        WordParserAccumulationCase.Long128Success,
        WordParserAccumulationCase.Long128FirstFailure, WordParserAccumulationCase.Long128LastFailure)]
    public override WordParserAccumulationCase Case { get; set; }
}
