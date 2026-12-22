@{
    src = @('Kotowari')
    benchmarks = @('Kotowari.Benchmarks.JsonParser', 'Kotowari.Benchmarks', 'SpracheJson.Reference')
    tests = @('Kotowari.Tests', 'Kotowari.Benchmarks.JsonParser.Tests', 'SpracheJson.Reference.Tests', 'scripts/ai/tests', 'scripts/benchmarks/tests')
    scripts = @('scripts', 'Kotowari.Benchmarks/Check-Stability.ps1')
    exclude = @('SpracheJson.Reference/Upstream')
}
