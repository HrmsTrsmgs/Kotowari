namespace Marimo.Kotowari.Benchmarks;

/// <summary>名前で子ノードを引けるオブジェクト。検証ではメンバーの列挙順を問わない。</summary>
/// <param name="Members">各メンバー名とその値の対応。</param>
internal sealed record BenchmarkJsonObject(IReadOnlyDictionary<string, BenchmarkJson> Members) : BenchmarkJson;
