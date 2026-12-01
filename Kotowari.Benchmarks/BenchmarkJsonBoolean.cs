namespace Marimo.Kotowari.Benchmarks;

/// <summary>字句 true または false に対応する真偽値ノード。</summary>
/// <param name="Value">解析した真偽値。</param>
internal sealed record BenchmarkJsonBoolean(bool Value) : BenchmarkJson;
