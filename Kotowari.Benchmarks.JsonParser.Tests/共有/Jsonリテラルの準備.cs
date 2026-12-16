namespace Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有;

/// <summary>両実装で同じ文字列表現と種別を持つリテラルを作る。</summary>
static class Jsonリテラルの準備
{
    /// <summary>値がnullの場合も、指定の種別を持つリテラルを用意する。</summary>
    internal static JsonLiteral ArrangeLiteral(string? value, LiteralType type)
        => value is null ? new("", type) { Value = null } : new(value, type);
}
