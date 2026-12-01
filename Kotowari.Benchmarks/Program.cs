using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Running;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>JSON入力の検証とBenchmarkDotNetによる計時を起動する入口です。</summary>
public static class Program
{
    /// <summary>検証モードでは計時を行わず全体の成否を終了コードに設定し、それ以外は計時を起動します。</summary>
    /// <param name="args">--validate を含む場合は検証専用（成功0、失敗1）。それ以外はBenchmarkDotNetに渡す引数。</param>
    public static void Main(string[] args)
    {
        if (args.Contains("--validate", StringComparer.Ordinal))
        {
            Environment.ExitCode = JsonParserBenchmarks.ValidateAll() ? 0 : 1;
            return;
        }

        var config = DefaultConfig.Instance.WithOptions(ConfigOptions.DisableOptimizationsValidator);
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config);
    }
}
