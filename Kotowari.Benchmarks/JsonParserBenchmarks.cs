using BenchmarkDotNet.Attributes;
using System.Text.Json;
using KotowariJson = Marimo.Kotowari.Benchmarks.JsonParser.Json;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>同じJSONテキストを解析し、各実装の時間と割り当てを比較します。</summary>
/// <remarks>入力の読み込みは計時外です。System.Text.Jsonは専用パーサーの参考値であり、各実装の戻り値が同じ型や構造であることは前提にしません。</remarks>
[MemoryDiagnoser]
public class JsonParserBenchmarks
{
    /// <summary>Setupで読み込んだ計時入力。計時・検証いずれも解析の前に初期化する。</summary>
    string json = null!;

    /// <summary>実行ファイルに同梱されたData/test.jsonを一度読み込み、全方式の共通入力にします。</summary>
    /// <exception cref="IOException">測定入力を読み込めない場合。</exception>
    [GlobalSetup]
    public void Setup()
        => json =
            File.ReadAllText(
                Path.Combine(AppContext.BaseDirectory, "Data", "test.json"));

    /// <summary>計時に使う入力を読み込み、6方式の結果を計時外で個別に検証して報告します。</summary>
    /// <returns>すべての方式がそれぞれの検証に通った場合はtrue。</returns>
    /// <exception cref="IOException">検証を開始する前に測定入力を読み込めなかった場合。</exception>
    public static bool ValidateAll()
    {
        var benchmarks = new JsonParserBenchmarks();
        benchmarks.Setup();
        return JsonBenchmarkValidation.Run(benchmarks, benchmarks.json);
    }

    /// <summary>KotowariのJSONサンプルで共通入力を解析し、比較の基準とします。</summary>
    /// <returns>JSONサンプルが構築したルートオブジェクト。</returns>
    /// <exception cref="JsonParser.ParseException">先頭にルートオブジェクトを読めない場合。</exception>
    [Benchmark(Baseline = true)]
    public object Kotowari() => KotowariJson.Parse(json);

    /// <summary>Pidginで組んだ比較用文法に共通入力を渡し、末尾まで解析します。</summary>
    /// <returns>比較用のJSON値ツリー。</returns>
    /// <exception cref="global::Pidgin.ParseException">比較用文法で入力の末尾まで解析できない場合。</exception>
    [Benchmark]
    public object Pidgin() => PidginJsonParser.Parse(json);

    /// <summary>Spracheで組んだ比較用文法に共通入力を渡し、末尾まで解析します。</summary>
    /// <returns>比較用のJSON値ツリー。</returns>
    /// <exception cref="global::Sprache.ParseException">比較用文法で入力の末尾まで解析できない場合。</exception>
    [Benchmark]
    public object Sprache() => SpracheJsonParser.Parse(json);

    /// <summary>旧SpracheJSONパッケージの公開入口で共通入力を解析します。</summary>
    /// <returns>パッケージ固有のJSONツリー。</returns>
    [Benchmark]
    public object SpracheJsonPackage() => SpracheJSON.JSON.Parse(json);

    /// <summary>Superpowerで組んだ比較用文法に共通入力を渡し、末尾まで解析します。</summary>
    /// <returns>比較用のJSON値ツリー。</returns>
    /// <exception cref="global::Superpower.ParseException">比較用文法で入力の末尾まで解析できない場合。</exception>
    [Benchmark]
    public object Superpower() => SuperpowerJsonParser.Parse(json);

    /// <summary>専用パーサーの参考値としてJsonDocumentで解析し、ルートを複製します。</summary>
    /// <returns>文書の破棄後も利用できるルート要素。</returns>
    /// <exception cref="JsonException">入力がJSON文書として不正な場合。</exception>
    [Benchmark]
    public JsonElement SystemTextJson()
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
