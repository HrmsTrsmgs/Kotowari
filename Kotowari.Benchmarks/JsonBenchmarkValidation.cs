using System.Reflection;
using System.Text.Json;
using KotowariJson = Marimo.Parser.Json;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>計時外で各方式の解析結果を確認する。ある方式が失敗しても他方式の検証と報告を続ける。</summary>
internal static class JsonBenchmarkValidation
{
    /// <summary>共通ツリーを返す3方式は参照値と照合し、Kotowariと旧SpracheJSONは別途ルートの全文消費を確認する。</summary>
    /// <param name="benchmarks">共通入力でセットアップ済みの計時対象。</param>
    /// <param name="input">セットアップで読み込まれたものと同じ入力。全文消費の確認にも使う。</param>
    /// <returns>参照解析を含むすべての検証が成功した場合はtrue。</returns>
    internal static bool Run(JsonParserBenchmarks benchmarks, string input)
    {
        // 参照値を一度だけ取得する。ここで失敗しても、参照値を使わない方式の検証は続ける。
        JsonElement reference = default;
        Exception? referenceFailure = null;
        try
        {
            reference = benchmarks.SystemTextJson();
        }
        catch (Exception exception)
        {
            referenceFailure = exception;
        }

        var allSucceeded = true;
        Report(nameof(benchmarks.Kotowari),
            () => CountFullyConsumed(benchmarks.Kotowari, () => KotowariConsumedInput(input)));
        CompareWithReference(nameof(benchmarks.Pidgin), benchmarks.Pidgin);
        CompareWithReference(nameof(benchmarks.Sprache), benchmarks.Sprache);
        Report(nameof(benchmarks.SpracheJsonPackage),
            () => CountFullyConsumed(benchmarks.SpracheJsonPackage, () => SprachePackageConsumedInput(input)));
        CompareWithReference(nameof(benchmarks.Superpower), benchmarks.Superpower);
        Report(nameof(benchmarks.SystemTextJson),
            () => referenceFailure is null ? CountNodes(reference) : throw referenceFailure);
        return allSucceeded;

        void CompareWithReference(string name, Func<object> parse) =>
            Report(name, () =>
            {
                var result = parse();
                if (referenceFailure is not null)
                {
                    throw new InvalidOperationException("System.Text.Json reference parsing failed.", referenceFailure);
                }

                var tree = (BenchmarkJson)result;
                if (!MatchesSystemTextJson(tree, reference))
                {
                    throw new InvalidOperationException("Result does not match System.Text.Json.");
                }

                return CountNodes(tree);
            }, "; matches SystemTextJson");

        void Report(string name, Func<int> validate, string matchDescription = "")
        {
            try
            {
                Console.WriteLine($"{name}: OK ({validate():N0} nodes{matchDescription})");
            }
            catch (Exception exception)
            {
                allSucceeded = false;
                Console.WriteLine($"{name}: FAILED - {exception.Message}");
            }
        }
    }

    /// <summary>計時入口が返した木のノード数を数える前に、別の解析で入力が末尾まで消費されることを確かめる。</summary>
    static int CountFullyConsumed(Func<object> parse, Func<bool> consumedInput)
    {
        var value = parse();
        if (!consumedInput())
        {
            throw new InvalidOperationException("Parser did not consume the entire input.");
        }

        return CountNodes(value);
    }

    /// <summary>Kotowariのルートが成功し、カーソルが元の入力の末尾にあるかを判定する。</summary>
    static bool KotowariConsumedInput(string input)
    {
        var result = KotowariJson.ParseDocument(input);
        return result.IsSuccess && result.Cursol.Index == input.Length;
    }

    /// <summary>固定版の旧SpracheJSONから非公開のルートパーサーを取得し、成功と残り入力の有無を調べる。</summary>
    /// <exception cref="InvalidOperationException">想定したルートのフィールドが存在しないか、型が異なる場合。</exception>
    static bool SprachePackageConsumedInput(string input)
    {
        // 固定版では初期化済みのこのフィールドからしかルートパーサーを取得できない。
        var parserField = typeof(SpracheJSON.JSON).Assembly.GetType("SpracheJSON.JSONParser")?
            .GetField("JObject", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("SpracheJSON root parser field was not found.");
        if (parserField.FieldType != typeof(Sprache.Parser<SpracheJSON.IJSONValue>))
        {
            throw new InvalidOperationException("SpracheJSON root parser field has an unexpected type.");
        }

        var parser = (Sprache.Parser<SpracheJSON.IJSONValue>)parserField.GetValue(null)!;
        var result = parser(new Sprache.Input(input));
        return result.WasSuccessful && result.Remainder.AtEnd;
    }

    /// <summary>Kotowariまたは旧SpracheJSONの木で、値をそれぞれ1ノードとして数える。</summary>
    /// <exception cref="InvalidOperationException">両実装の既知のJSONノード以外を渡した場合。</exception>
    static int CountNodes(object result) => result switch
    {
        Marimo.Parser.JsonObject value => 1 + value.Pairs.Values.Sum(CountNodes),
        Marimo.Parser.JsonArray value => 1 + value.Elements.Sum(CountNodes),
        Marimo.Parser.JsonLiteral => 1,
        SpracheJSON.JSONObject value => 1 + value.Pairs.Values.Sum(CountNodes),
        SpracheJSON.JSONArray value => 1 + value.Elements.Sum(CountNodes),
        SpracheJSON.JSONLiteral => 1,
        _ => throw new InvalidOperationException($"Unknown JSON result type: {result.GetType()}")
    };

    /// <summary>比較用の木で、各コンテナー自身と再帰的にたどったすべての値を数える。</summary>
    static int CountNodes(BenchmarkJson result) => result switch
    {
        BenchmarkJsonObject value => 1 + value.Members.Values.Sum(CountNodes),
        BenchmarkJsonArray value => 1 + value.Elements.Sum(CountNodes),
        BenchmarkJsonBoolean or BenchmarkJsonNull or BenchmarkJsonNumber or BenchmarkJsonString => 1
    };

    /// <summary>参照側のJsonElementで、プロパティ名を含めずコンテナーとその子の値を数える。</summary>
    static int CountNodes(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => 1 + element.EnumerateObject().Sum(property => CountNodes(property.Value)),
        JsonValueKind.Array => 1 + element.EnumerateArray().Sum(CountNodes),
        _ => 1
    };

    /// <summary>キーと値の対応、配列順、葉の型と値を再帰的に照合する。数値は値変換せず元の字句で比較する。</summary>
    static bool MatchesSystemTextJson(BenchmarkJson result, JsonElement expected) => result switch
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
