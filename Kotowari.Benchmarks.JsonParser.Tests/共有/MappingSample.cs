namespace Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有;

/// <summary>JSONのキーと同名の公開プロパティとフィールドで、CLR値の読み書きを検証する。</summary>
public sealed class MappingSample
{
    /// <summary>文字列プロパティへの名前による割り当てを確認する。</summary>
    public string? Name { get; set; }
    /// <summary>JSON数値をdoubleで受け取るプロパティ。</summary>
    public double Count { get; set; }
    /// <summary>プロパティだけでなく公開フィールドも変換対象であることを確認する。</summary>
    public string Marker = "";
}
