namespace Marimo.Kotowari.Benchmarks;

/// <summary>要素の順序を保持する配列ノード。</summary>
/// <param name="Elements">入力順に並べた子ノード。</param>
internal sealed record BenchmarkJsonArray(IReadOnlyList<BenchmarkJson> Elements) : BenchmarkJson;
