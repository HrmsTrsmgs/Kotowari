using System.Text.Json;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>比較用JSONツリーの型と内容を参照ノードと照合する。</summary>
internal static class BenchmarkJsonTreeComparer
{
    /// <summary>キーと値の対応、配列順、葉の型と値を再帰的に照合する。数値は元の字句で比較する。</summary>
    internal static bool MatchesSystemTextJson(BenchmarkJson result, JsonElement expected) => result switch
    {
        BenchmarkJsonObject value => expected.ValueKind == JsonValueKind.Object
            && value.Members.Count == expected.EnumerateObject().Count()
            && value.Members.All(member => expected.TryGetProperty(member.Key, out var expectedValue)
                && MatchesSystemTextJson(member.Value, expectedValue)),
        BenchmarkJsonArray value => expected.ValueKind == JsonValueKind.Array
            && value.Elements.Count == expected.GetArrayLength()
            && value.Elements.Select((element, index) => MatchesSystemTextJson(element, expected[index])).All(it => it),
        BenchmarkJsonBoolean value => expected.ValueKind is JsonValueKind.True or JsonValueKind.False
            && value.Value == expected.GetBoolean(),
        BenchmarkJsonNull => expected.ValueKind == JsonValueKind.Null,
        BenchmarkJsonNumber value => expected.ValueKind == JsonValueKind.Number
            && string.Equals(value.Value, expected.GetRawText(), StringComparison.Ordinal),
        BenchmarkJsonString value => expected.ValueKind == JsonValueKind.String
            && string.Equals(value.Value, expected.GetString(), StringComparison.Ordinal)
    };
}
