@{
    src = @('Kotowari', 'JsonParser', 'Kotowari.Benchmarks', 'SpracheJson.Reference')
    tests = @('Kotowari.Tests', 'JsonParserのテスト', 'SpracheJson.Reference.Tests', 'scripts/ai/tests', 'scripts/benchmarks/tests')
    scripts = @('scripts', 'Kotowari.Benchmarks/Check-Stability.ps1')
    exclude = @('SpracheJson.Reference/Upstream')
}
