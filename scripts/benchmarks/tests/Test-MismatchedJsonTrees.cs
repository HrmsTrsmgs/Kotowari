#:property PublishAot=false

using System.Reflection;
using System.Text.Json;

var benchmark = Assembly.LoadFrom(Path.GetFullPath(args[0]));
var parser = benchmark.GetType("Marimo.Kotowari.Benchmarks.PidginJsonParser", throwOnError: true)!;
var comparer = benchmark.GetType("Marimo.Kotowari.Benchmarks.BenchmarkJsonTreeComparer", throwOnError: true)!;
var parse = parser.GetMethod("Parse")!;
var matches = comparer.GetMethod("MatchesSystemTextJson", BindingFlags.Static | BindingFlags.NonPublic)!;

RejectDifference("""["1", 1]""", """[1, "1"]""", "reversed array elements");
RejectDifference("1", "1.0", "different number lexemes");

void RejectDifference(string referenceJson, string parsedJson, string difference)
{
    using var reference = JsonDocument.Parse(referenceJson);
    var parsed = parse.Invoke(null, [parsedJson]);

    if ((bool)matches.Invoke(null, [parsed, reference.RootElement])!)
    {
        throw new InvalidOperationException($"Expected the JSON tree comparison to reject {difference}.");
    }
}
