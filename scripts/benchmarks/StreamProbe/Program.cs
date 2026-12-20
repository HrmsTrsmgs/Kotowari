using Marimo.Kotowari.Benchmarks.JsonParser;
using Marimo.Kotowari.Core;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace Marimo.Kotowari.Benchmarks.StreamProbe;

/// <summary>1プロセスで1つの入力と読み取り経路を検証し、指定時だけ計時する。</summary>
static class Program
{
    /// <summary>実行条件と解析結果を確認し、成功時だけ標準出力に1行のJSONを返す。</summary>
    /// <param name="args">入力名、SまたはU、入力ファイル、validateまたはmeasure、10進のCPUマスク。</param>
    /// <returns>成功は0、引数または実行場所の不備は2、環境・入力・結果の不一致などは1。</returns>
    static int Main(string[] args)
    {
        if (args.Length != 5 || args[0] is not ("original" or "minified" or "dense")
            || args[1] is not ("S" or "U") || args[3] is not ("validate" or "measure")
            || !long.TryParse(args[4], NumberStyles.None, CultureInfo.InvariantCulture, out var affinity)
            || affinity <= 0 || (affinity & (affinity - 1)) != 0)
        {
            Console.Error.WriteLine("入力、経路、ファイル、モード、単一CPUのマスクを指定してください。");
            return 2;
        }

        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true")
        {
            Console.Error.WriteLine("検証と計時は GitHub Actions に限定しています。");
            return 2;
        }

        try
        {
            using var process = Process.GetCurrentProcess();
            if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64
                || Environment.Version != new Version(11, 0, 1)
                || Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") != "1"
                || Environment.GetEnvironmentVariable("DOTNET_TieredPGO") != "1"
                || Environment.GetEnvironmentVariable("DOTNET_ReadyToRun") != "0")
            {
                Console.Error.WriteLine("ランタイムまたはJIT設定が計測条件と異なります。");
                return 1;
            }

            process.ProcessorAffinity = (nint)affinity;
            if (process.ProcessorAffinity.ToInt64() != affinity)
            {
                Console.Error.WriteLine("指定されたCPUを使用できません。");
                return 1;
            }

            var json = Run(process, args[0], args[1], args[2], args[3], affinity);
            process.Refresh();
            if (process.ProcessorAffinity.ToInt64() != affinity)
            {
                Console.Error.WriteLine("実行中にCPUマスクが変わりました。");
                return 1;
            }

            Console.WriteLine(json);
            return 0;
        }
        catch (Exception error)
        {
            // ファイル名や実行環境のパスが含まれ得るメッセージとスタックは公開しない。
            Console.Error.WriteLine($"検証または計測に失敗しました。例外の種類は {error.GetType().Name} です。");
            return 1;
        }
    }

    /// <summary>入力と全文消費を確認し、最後の結果木も検証した後に計測条件と観測値をまとめる。</summary>
    /// <param name="process">CPUを固定した現在のプロセス。</param>
    /// <param name="input">照合する固定入力名。</param>
    /// <param name="route">文字列へ復号するS、またはUTF-8を直接読むU。</param>
    /// <param name="path">読み取り専用で開く入力ファイル。</param>
    /// <param name="mode">検証のみのvalidate、または検証後に計時するmeasure。</param>
    /// <param name="affinity">実際の設定と照合済みのCPUマスク。</param>
    /// <returns>検証のみなら空のバッチ配列を含む、改行のないJSON。</returns>
    /// <exception cref="InvalidDataException">入力、全文消費、または結果木が期待値と異なる。</exception>
    /// <exception cref="IOException">入力または読み込み済みのDLLを読み取れない。</exception>
    static string Run(Process process, string input, string route, string path, string mode, long affinity)
    {
        var expected = InputContract.For(input);
        var source = File.ReadAllBytes(path);
        var inputHash = expected.VerifyInput(source);
        var parser = new StreamParser(source, route == "U", expected.Characters);
        var root = parser.Parse(out var consumed);
        var (nodes, treeHash) = expected.VerifyTree(root);
        var coreHash = HashAssembly(typeof(Cursol).Assembly);
        var callerHash = HashAssembly(typeof(Json).Assembly);
        var hostHash = HashAssembly(typeof(Program).Assembly);
        Batch[] batches = [];
        if (mode == "measure")
        {
            batches = Measure(process, parser, out var last);
            expected.VerifyTree(last);
        }
        else
        {
            expected.VerifyTree(parser.Parse());
        }

        return System.Text.Json.JsonSerializer.Serialize(new
        {
            input,
            route,
            mode,
            inputHash,
            treeHash,
            nodes,
            consumed,
            runtime = Environment.Version.ToString(),
            affinity,
            coreHash,
            callerHash,
            hostHash,
            batches
        }, JsonSerializerOptions.Web);
    }

    /// <summary>実際にロードされたDLLを読み取り、その内容のSHA-256を求める。</summary>
    /// <param name="assembly">既定のロードコンテキストで使用中のアセンブリ。</param>
    /// <returns>大文字16進表記のハッシュ。</returns>
    /// <exception cref="IOException">DLLを読み取れない。</exception>
    static string HashAssembly(Assembly assembly)
    {
        using var stream = File.OpenRead(assembly.Location);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    /// <summary>32回暖機し、前の結果を保持した強制GCの後、連続2解析を1組として8組計時する。</summary>
    /// <param name="process">CPU時間を取得する現在のプロセス。</param>
    /// <param name="parser">検証と同じ入力と経路を使うパーサー。</param>
    /// <param name="last">最後に計時した解析の結果。計時外の照合に使う。</param>
    /// <returns>取得順の全8組。各値は1解析あたりに換算済み。</returns>
    /// <exception cref="InvalidDataException">暖機または計時中に全文を解析できなかった。</exception>
    static Batch[] Measure(Process process, StreamParser parser, out JsonObject last)
    {
        var previous = parser.Parse();
        for (var i = 1; i < 32; i++)
        {
            previous = parser.Parse();
        }

        var batches = new Batch[8];
        for (var i = 0; i < batches.Length; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            GC.KeepAlive(previous);

            var cpuStart = process.TotalProcessorTime;
            var allocatedStart = GC.GetAllocatedBytesForCurrentThread();
            var start = Stopwatch.GetTimestamp();
            var first = parser.Parse();
            previous = parser.Parse();
            var end = Stopwatch.GetTimestamp();
            var allocatedEnd = GC.GetAllocatedBytesForCurrentThread();
            var cpuEnd = process.TotalProcessorTime;
            GC.KeepAlive(first);

            batches[i] = new(
                (end - start) * 1000.0 / Stopwatch.Frequency / 2,
                (cpuEnd - cpuStart).TotalMilliseconds / 2,
                (allocatedEnd - allocatedStart) / 2.0);
        }

        last = previous;
        return batches;
    }

    /// <summary>1組の観測値を1解析あたりで保持する。</summary>
    /// <param name="WallMs">読み取りから結果生成までの経過ミリ秒。</param>
    /// <param name="CpuMs">同じ区間を挟んで取得したプロセスのCPUミリ秒。</param>
    /// <param name="Bytes">解析スレッドで割り当てたバイト数。</param>
    readonly record struct Batch(double WallMs, double CpuMs, double Bytes);
}
