namespace Marimo.Kotowari.Benchmarks;

/// <summary>比較用文法が読み取った引用符の内側の文字列。</summary>
/// <param name="Value">区切りの引用符を含まない値。</param>
internal sealed record BenchmarkJsonString(string Value) : BenchmarkJson;
