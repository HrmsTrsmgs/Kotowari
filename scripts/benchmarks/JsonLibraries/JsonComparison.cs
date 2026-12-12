using System.Reflection;
using SpracheJson;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>固定上流が全文を読んで返した木を、計時する四方式の共通の期待値にする。</summary>
internal static class JsonComparison
{
    /// <summary>計時用の入口と消費位置を検証する入口の両方を同じ入力で照合する。</summary>
    internal static void Verify(
        string input,
        (string Name, Func<string, JsonObject> Parse, Func<string, JsonObject> ParseComplete)[] methods)
    {
        var reference = ReadUpstream(input);
        foreach (var (name, parse, parseComplete) in methods)
        {
            CompareTrees(parseComplete(input), reference);
            var nodes = CompareTrees(parse(input), reference);
            Console.WriteLine($"{name} matched {nodes} nodes for {input.Length} characters.");
        }
    }

    /// <summary>公開のParseは終端を要求しないので、固定上流が使うルートで残り入力を確認する。</summary>
    internal static JsonObject ReadUpstream(string input)
    {
        var parser = typeof(Json).Assembly.GetType("SpracheJson.JsonParser", throwOnError: true);
        var field = parser?.GetField("JObject", BindingFlags.Static | BindingFlags.NonPublic);
        if (field?.GetValue(null) is not Sprache.Parser<IJsonValue> root)
            throw new InvalidOperationException("Missing upstream root parser.");

        var result = root(new Sprache.Input(input));
        if (!result.WasSuccessful || !result.Remainder.AtEnd)
            throw new InvalidDataException("SpracheJson did not consume the complete input.");
        return (JsonObject)result.Value;
    }

    /// <summary>キーと要素の順序、リテラルの型・値を照合し、一致したノードの総数を返す。</summary>
    static int CompareTrees(IJsonValue actual, IJsonValue expected)
    {
        switch (actual, expected)
        {
            case (JsonObject left, JsonObject right) when left.Pairs.Keys.SequenceEqual(right.Pairs.Keys):
                return 1 + left.Pairs.Values.Zip(right.Pairs.Values, CompareTrees).Sum();
            case (JsonArray left, JsonArray right) when left.Elements.Count == right.Elements.Count:
                return 1 + left.Elements.Zip(right.Elements, CompareTrees).Sum();
            case (JsonLiteral left, JsonLiteral right)
                when left.ValueType == right.ValueType && left.Value == right.Value:
                return 1;
            default:
                throw new InvalidDataException("The result tree differs from SpracheJson.");
        }
    }
}
