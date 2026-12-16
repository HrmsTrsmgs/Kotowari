// Verifies the Kotowari JSON benchmark input and emits a comparable tree fingerprint.
// Copy this file to the repository root as VerifyJson.cs, then run:
// dotnet run --file <repository-root>/VerifyJson.cs -c Release -- <input> <absolute-result.json>
#:project ./Kotowari.Benchmarks.JsonParser/Marimo.Kotowari.Benchmarks.JsonParser.csproj
#:property PublishAot=false

using Marimo.Kotowari;
using Marimo.Kotowari.Benchmarks.JsonParser;
using Marimo.Kotowari.Core;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2)
    throw new ArgumentException("Expected the benchmark input path and an absolute result path.");

var inputPath = Path.GetFullPath(args[0]);
var resultPath = Path.GetFullPath(args[1]);
if (!Path.IsPathFullyQualified(args[1]))
    throw new ArgumentException("The result path must be absolute.", nameof(args));
if (File.Exists(resultPath))
    throw new IOException($"The result file already exists: {resultPath}");

var text = File.ReadAllText(inputPath);
var rootParser = GetRootParser();
var parseResult = rootParser.Parse(new Cursol(text));
if (!parseResult.IsSuccess)
    throw new InvalidOperationException("Kotowari root parser failed.");

var consumed = parseResult.Cursol.Index;
if (consumed != text.Length)
    throw new InvalidOperationException($"Kotowari root parser consumed {consumed}/{text.Length} characters.");

IJsonValue rootValue = parseResult.Parsed;
var publicValue = Json.Parse(text);
var rootTree = SerializeTree(rootValue);
var publicTree = SerializeTree(publicValue);
if (!rootTree.Bytes.AsSpan().SequenceEqual(publicTree.Bytes))
    throw new InvalidOperationException("Json.Parse and the root parser returned different trees.");

var treeHash = Convert.ToHexString(SHA256.HashData(rootTree.Bytes));
var output =
    JsonSerializer.Serialize(
        new { Characters = text.Length, Consumed = consumed, Nodes = rootTree.Nodes, TreeHash = treeHash },
        new JsonSerializerOptions { WriteIndented = true });
var outputDirectory =
    Path.GetDirectoryName(resultPath)
        ?? throw new InvalidOperationException("The result path has no parent directory.");
Directory.CreateDirectory(outputDirectory);
using var outputWriter = new StreamWriter(File.Open(resultPath, FileMode.CreateNew, FileAccess.Write));
outputWriter.WriteLine(output);

/// <summary>Finds the root parser field used by the checkout, including revisions that only expose JObject.</summary>
static Parser<JsonObject> GetRootParser()
{
    const BindingFlags ParserFieldFlags = BindingFlags.Static | BindingFlags.NonPublic;
    var field =
        typeof(Json).GetField("Document", ParserFieldFlags)
            ?? typeof(Json).GetField("JObject", ParserFieldFlags);
    return field?.GetValue(null) as Parser<JsonObject>
        ?? throw new InvalidOperationException($"Kotowari root parser field '{field?.Name ?? "JObject"}' was not found.");
}

static (byte[] Bytes, int Nodes) SerializeTree(IJsonValue root)
{
    using var stream = new MemoryStream();
    using (var writer = new BinaryWriter(stream))
    {
        var nodes = 0;
        WriteNode(writer, root, ref nodes);
        writer.Flush();
        return (stream.ToArray(), nodes);
    }
}

static void WriteNode(BinaryWriter writer, IJsonValue value, ref int nodes)
{
    nodes++;
    switch (value)
    {
        case JsonObject jsonObject:
            writer.Write((byte)'O');
            writer.Write(jsonObject.Pairs.Count);
            foreach (var pair in jsonObject.Pairs)
            {
                WriteString(writer, pair.Key);
                WriteNode(writer, pair.Value, ref nodes);
            }
            break;

        case JsonArray jsonArray:
            writer.Write((byte)'A');
            writer.Write(jsonArray.Elements.Count);
            foreach (var element in jsonArray.Elements)
                WriteNode(writer, element, ref nodes);
            break;

        case JsonLiteral literal:
            writer.Write((byte)'L');
            WriteString(writer, literal.ValueType.ToString());
            writer.Write(literal.Value is not null);
            if (literal.Value is not null)
                WriteString(writer, literal.Value);
            break;

        default:
            throw new InvalidOperationException($"Unsupported JSON node type: {value.GetType().FullName}");
    }
}

static void WriteString(BinaryWriter writer, string value)
{
    writer.Write(value.Length);
    foreach (var character in value)
        writer.Write((ushort)character);
}
