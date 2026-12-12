#!/usr/bin/env dotnet
// Build with dotnet build scripts/benchmarks/Measure-JsonLibraries.cs -c Release -o <output>
// Run the DLL with --validate before timing launches 0 to 7 on the same Windows runner.
#:project ../../Kotowari.Benchmarks/Marimo.Kotowari.Benchmarks.csproj
#:project ../../SpracheJson.Reference/SpracheJson.Reference.csproj
#:include ./JsonLibraries/*.cs
#:include ../../JsonParser/JsonStringCharacterParser.cs
#:property PublishAot=false

using Marimo.Kotowari.Benchmarks;
using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;

var input = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "test.json"));
(string Name, Func<string, SpracheJson.JsonObject> Parse, Func<string, SpracheJson.JsonObject> ParseComplete)[] methods =
[
    ("SpracheJson", SpracheJson.Json.Parse, JsonComparison.ReadUpstream),
    ("Kotowari", KotowariJson.Parse, KotowariJson.ParseComplete),
    ("Pidgin", PidginJson.Parse, PidginJson.ParseComplete),
    ("Superpower", SuperpowerJson.Parse, SuperpowerJson.ParseComplete)
];

if (args is ["--validate"])
{
    JsonComparison.Verify(input, methods);
    return;
}

if (args.Length != 1 || !int.TryParse(args[0], out var launch) || launch is < 0 or > 7)
    throw new ArgumentException("Expected --validate or a launch number from 0 through 7.");
if (!OperatingSystem.IsWindows() || Environment.Version.Major != 11)
    throw new PlatformNotSupportedException("Expected .NET 11 on Windows.");

var tieredCompilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation");
var tieredPgo = Environment.GetEnvironmentVariable("DOTNET_TieredPGO");
var readyToRun = Environment.GetEnvironmentVariable("DOTNET_ReadyToRun");
if (tieredCompilation != "1" || tieredPgo != "1" || readyToRun != "0")
    throw new InvalidOperationException("Set TieredCompilation=1, TieredPGO=1, and ReadyToRun=0 before launching.");

using var process = Process.GetCurrentProcess();
var allowed = process.ProcessorAffinity.ToInt64();
var affinity = (allowed & 4) != 0 ? 4 : allowed & -allowed;
process.ProcessorAffinity = new IntPtr(affinity);
if (process.ProcessorAffinity.ToInt64() != affinity)
    throw new InvalidOperationException("The requested CPU affinity was not applied.");

// Each method occupies every position and follows each other method once per launch.
int[][] williamsOrders =
[
    [0, 1, 3, 2],
    [1, 2, 0, 3],
    [2, 3, 1, 0],
    [3, 0, 2, 1]
];

const int warmupsPerMethod = 16;
const int parsesPerBatch = 2;
var warmupOrder = williamsOrders[launch % williamsOrders.Length];
for (var iteration = 0; iteration < warmupsPerMethod; iteration++)
    foreach (var index in warmupOrder)
        GC.KeepAlive(methods[index].Parse(input));

var rows = new List<object>();
for (var round = 0; round < williamsOrders.Length; round++)
{
    var order = williamsOrders[(launch + round) % williamsOrders.Length];
    foreach (var index in order)
    {
        var (name, parse, _) = methods[index];
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: false);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: false);

        var cpuBefore = process.TotalProcessorTime;
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var i = 0; i < parsesPerBatch; i++)
            GC.KeepAlive(parse(input));
        var elapsed = Stopwatch.GetElapsedTime(started);
        var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        var cpuTime = process.TotalProcessorTime - cpuBefore;

        rows.Add(new
        {
            round,
            name,
            ms = elapsed.TotalMilliseconds / parsesPerBatch,
            bytes = allocatedBytes / parsesPerBatch,
            cpuMs = cpuTime.TotalMilliseconds / parsesPerBatch
        });
    }
}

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
    warmupsPerMethod,
    parsesPerBatch,
    rows
};
Console.WriteLine(JsonSerializer.Serialize(result));
