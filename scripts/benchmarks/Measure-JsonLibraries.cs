using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Reports;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.Emit;
using Perfolizer.Mathematics.OutlierDetection;
using SpracheJson;
using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>同じプロセスと論理CPUで四方式を二つの入力に適用する。</summary>
public class JsonLibraryBenchmarks
{
    /// <summary>8条件のWilliams順序。起動ごとに各番号を一つ進め、位置と直前の条件を均等にする。</summary>
    static readonly int[] order = [0, 1, 7, 2, 6, 3, 5, 4];

    /// <summary>起動ごとの順序を選ぶ。BenchmarkDotNetの計時もこのプロセスで行う。</summary>
    static int launch;

    /// <summary>実際のセットアップ順。想定外の並べ替えがあれば結果を採用しない。</summary>
    static readonly List<int> started = [];

    /// <summary>両入力の文字列を計時外で準備し、同一起動内の四方式で共有する。</summary>
    static readonly Lazy<string[]> inputs = new(() => [JsonComparison.LoadInput(false), JsonComparison.LoadInput(true)]);

    /// <summary>整形版と空白除去版をそれぞれ4回ずつ使う。</summary>
    static readonly string[] variants = ["formatted", "compact"];

    /// <summary>1反復あたりの解析回数。</summary>
    const int parses = 2;

    /// <summary>全方式を交互に実行し、各方式に2入力合わせて16回の事前実行を与える。</summary>
    const int preparationRounds = 8;

    /// <summary>事前実行の後にBenchmarkDotNetで各条件を16回解析して暖機する。</summary>
    const int warmups = 8;

    /// <summary>各起動で集計に使う反復数。</summary>
    const int iterations = 4;

    /// <summary>同じ起動内での実行位置。条件の対応は出力の各行に記録する。</summary>
    [Params(0, 1, 2, 3, 4, 5, 6, 7)]
    public int Position { get; set; }

    /// <summary>セットアップで選んだ計時用の入口と入力。</summary>
    (Func<string, JsonObject> Parse, string Input) target;

    /// <summary>起動番号と実行位置から、方式と入力を一意に選ぶ。</summary>
    static (int Method, int Variant) SelectCase(int position)
    {
        var index = (order[position] + launch) % order.Length;
        return (index % JsonComparison.Methods.Length, index / JsonComparison.Methods.Length);
    }

    /// <summary>特定の方式を優先せず、計時開始前に全方式に同じ事前実行の機会を与える。</summary>
    static void PrepareAllCases()
    {
        for (var round = 0; round < preparationRounds; round++)
        {
            for (var position = 0; position < order.Length; position++)
            {
                var (method, variant) = SelectCase(position);
                GC.KeepAlive(JsonComparison.Methods[method].Parse(inputs.Value[variant]));
            }
        }
    }

    /// <summary>方式の選択と入力の準備を計時外で済ませる。</summary>
    [GlobalSetup]
    public void Setup()
    {
        var (method, variant) = SelectCase(Position);
        target = (JsonComparison.Methods[method].Parse, inputs.Value[variant]);
        started.Add(Position);
    }

    /// <summary>メモリ上の文字列から構文木を生成する。</summary>
    /// <returns>固定したSpracheJsonと同じ型のルートオブジェクト。</returns>
    [Benchmark]
    public JsonObject Parse() => target.Parse(target.Input);

    /// <summary>両入力の検証、または指定した順序での1起動分の計測を行う。</summary>
    /// <param name="args">検証には --validate、計測には0から7の起動番号を指定する。</param>
    public static void Main(string[] args)
    {
        if (args is ["--validate"])
        {
            JsonComparison.Verify();
            return;
        }

        if (args.Length != 1 || !int.TryParse(args[0], out launch) || launch < 0 || launch >= order.Length)
            throw new ArgumentException("Expected --validate or a launch number from 0 through 7.");
        if (!OperatingSystem.IsWindows() || Environment.Version.Major != 11)
            throw new PlatformNotSupportedException("Expected .NET 11 on Windows.");

        var tieredCompilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation");
        var tieredPgo = Environment.GetEnvironmentVariable("DOTNET_TieredPGO");
        var readyToRun = Environment.GetEnvironmentVariable("DOTNET_ReadyToRun");
        if (tieredCompilation != "1" || tieredPgo != "1" || readyToRun != "0")
            throw new InvalidOperationException("Expected tiering and PGO enabled, ReadyToRun disabled.");

        using var process = Process.GetCurrentProcess();
        var allowed = process.ProcessorAffinity.ToInt64();
        var affinity = (allowed & 4) != 0 ? 4 : allowed & -allowed;
        process.ProcessorAffinity = new IntPtr(affinity);
        if (process.ProcessorAffinity.ToInt64() != affinity)
            throw new InvalidOperationException("The requested CPU affinity was not applied.");

        PrepareAllCases();
        var summary = BenchmarkRunner.Run<JsonLibraryBenchmarks>(Configuration(affinity));
        if (summary.HasCriticalValidationErrors || summary.Reports.Length != order.Length ||
            !started.SequenceEqual(Enumerable.Range(0, order.Length)))
            throw new InvalidDataException("BenchmarkDotNet did not run all eight cases in the expected order.");

        var result = new
        {
            launch,
            runtime = RuntimeInformation.FrameworkDescription,
            os = RuntimeInformation.OSDescription,
            architecture = RuntimeInformation.ProcessArchitecture.ToString(),
            serverGc = GCSettings.IsServerGC,
            gcLatencyMode = GCSettings.LatencyMode.ToString(),
            affinity,
            tieredCompilation,
            tieredPgo,
            readyToRun,
            preparationRounds,
            warmups,
            parses,
            iterations,
            rows = summary.Reports.Select(ReadCase).ToArray()
        };
        Console.WriteLine(JsonSerializer.Serialize(result));
    }

    /// <summary>起動は外側で繰り返し、同じプロセス内で8条件を測る。外れ値は除外しない。</summary>
    static ManualConfig Configuration(long affinity)
    {
        var job = Job.Default
            .WithToolchain(InProcessEmitToolchain.Default)
            .WithAffinity(new IntPtr(affinity))
            .DontEnforcePowerPlan()
            .WithLaunchCount(1)
            .WithWarmupCount(warmups)
            .WithIterationCount(iterations)
            .WithInvocationCount(parses)
            .WithUnrollFactor(1)
            .WithOutlierMode(OutlierMode.DontRemove)
            .WithId("JsonLibraries");

        return ManualConfig.Create(DefaultConfig.Instance)
            .WithOptions(ConfigOptions.DisableLogFile)
            .AddDiagnoser(MemoryDiagnoser.Default)
            .AddJob(job);
    }

    /// <summary>暖機・計時回数を検証し、反復ごとの時間と1解析あたりの割り当てを残す。</summary>
    static object ReadCase(BenchmarkReport report)
    {
        var benchmark = report.BenchmarkCase;
        var position = (int)(benchmark.Parameters[nameof(Position)] ?? throw new InvalidDataException());
        var (method, variant) = SelectCase(position);
        var warmupRuns = report.AllMeasurements.Where(it => it.IterationMode == IterationMode.Workload &&
            it.IterationStage == IterationStage.Warmup).ToArray();
        var results = report.GetResultRuns();
        var bytes = report.GcStats.GetBytesAllocatedPerOperation(benchmark);
        if (!report.Success || warmupRuns.Length != warmups || results.Count != iterations ||
            warmupRuns.Concat(results).Any(it => it.Operations != parses || !double.IsFinite(it.Nanoseconds) || it.Nanoseconds <= 0) ||
            bytes is null or <= 0)
            throw new InvalidDataException($"Incomplete BenchmarkDotNet measurements at position {position}.");

        return new
        {
            position,
            name = JsonComparison.Methods[method].Name,
            input = variants[variant],
            warmupMs = warmupRuns.Select(MillisecondsPerParse).ToArray(),
            ms = results.Select(MillisecondsPerParse).ToArray(),
            bytes
        };
    }

    /// <summary>2解析の合計ナノ秒を1解析あたりのミリ秒に直す。</summary>
    static double MillisecondsPerParse(Measurement measurement)
        => measurement.Nanoseconds / measurement.Operations / 1e6;
}
