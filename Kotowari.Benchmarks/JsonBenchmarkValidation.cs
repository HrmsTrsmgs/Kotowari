using System.Reflection;
using System.Text.Json;
using KotowariJson = Marimo.Kotowari.Benchmarks.JsonParser.Json;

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
        var reference = ReadReference(benchmarks);
        var allSucceeded =
            Report(
                nameof(benchmarks.Kotowari),
                () => CountFullyConsumed(benchmarks.Kotowari, () => KotowariConsumedInput(input)));
        // 先に失敗した方式があっても、残りの方式をすべて実行して報告する。
        allSucceeded &= ReportComparison(nameof(benchmarks.Pidgin), benchmarks.Pidgin);
        allSucceeded &= ReportComparison(nameof(benchmarks.Sprache), benchmarks.Sprache);
        allSucceeded &=
            Report(
                nameof(benchmarks.SpracheJsonPackage),
                () => CountFullyConsumed(benchmarks.SpracheJsonPackage, () => SprachePackageConsumedInput(input)));
        allSucceeded &= ReportComparison(nameof(benchmarks.Superpower), benchmarks.Superpower);
        allSucceeded &=
            Report(
                nameof(benchmarks.SystemTextJson),
                () => reference.Failure is null ? CountNodes(reference.Root) : throw reference.Failure);
        return allSucceeded;

        bool ReportComparison(string name, Func<object> parse)
            => Report(name, () => CountMatchingNodes(parse, reference), "; matches SystemTextJson");
    }

    /// <summary>参照解析を一度だけ実行し、失敗時も各方式を検証できるよう例外を返す。</summary>
    static (JsonElement Root, Exception? Failure) ReadReference(JsonParserBenchmarks benchmarks)
    {
        try
        {
            return (benchmarks.SystemTextJson(), null);
        }
        catch (Exception exception)
        {
            return (default, exception);
        }
    }

    /// <summary>比較用アダプターを解析して結果を照合し、一致した木のノード数を返す。</summary>
    static int CountMatchingNodes(Func<object> parse, (JsonElement Root, Exception? Failure) reference)
    {
        var result = parse();
        if (reference.Failure is not null)
        {
            throw new InvalidOperationException("System.Text.Json reference parsing failed.", reference.Failure);
        }

        var tree = (BenchmarkJson)result;
        if (!BenchmarkJsonTreeComparer.MatchesSystemTextJson(tree, reference.Root))
        {
            throw new InvalidOperationException("Result does not match System.Text.Json.");
        }

        return CountNodes(tree);
    }

    /// <summary>1方式の検証結果を表示し、続く方式の検証を妨げず成否を返す。</summary>
    static bool Report(string name, Func<int> validate, string matchDescription = "")
    {
        try
        {
            Console.WriteLine($"{name}: OK ({validate():N0} nodes{matchDescription})");
            return true;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"{name}: FAILED - {exception.Message}");
            return false;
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
        var parserField =
            typeof(SpracheJSON.JSON).Assembly.GetType("SpracheJSON.JSONParser")?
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
        JsonParser.JsonObject value => 1 + value.Pairs.Values.Sum(CountNodes),
        JsonParser.JsonArray value => 1 + value.Elements.Sum(CountNodes),
        JsonParser.JsonLiteral => 1,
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
}
