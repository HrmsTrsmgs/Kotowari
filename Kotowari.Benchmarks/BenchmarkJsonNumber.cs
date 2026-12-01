namespace Marimo.Kotowari.Benchmarks;

/// <summary>数値へ変換せず、元の表記を照合するための数値ノード。</summary>
/// <param name="Value">符号、小数点、指数表記を含む入力から取得した字句。</param>
internal sealed record BenchmarkJsonNumber(string Value) : BenchmarkJson;
