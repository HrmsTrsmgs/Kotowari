using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using SpracheJson;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>固定上流が整形済みの全文を読んで返した木を、四方式と両入力の共通の期待値にする。</summary>
internal static class JsonComparison
{
    /// <summary>計時と検証で同じ解析入口を使い、全文消費の確認だけを計時から分ける。</summary>
    internal static readonly (string Name, Func<string, JsonObject> Parse, Func<string, JsonObject> ParseComplete)[] Methods =
    [
        ("SpracheJson", Json.Parse, ReadUpstream),
        ("Kotowari", KotowariJson.Parse, KotowariJson.ParseComplete),
        ("Pidgin", PidginJson.Parse, PidginJson.ParseComplete),
        ("Superpower", SuperpowerJson.Parse, SuperpowerJson.ParseComplete)
    ];

    /// <summary>計時の前に、指定した入力が測定記録と同じバイト列であることを確認する。</summary>
    internal static string LoadInput(bool compact)
    {
        var formatted = ReadFormattedInput();
        return compact ? CompactInput(formatted.Text).Text : formatted.Text;
    }

    /// <summary>整形済みの入力と、そこから字句間の空白だけを除いた入力を同じ木と照合する。</summary>
    internal static void Verify()
    {
        var formatted = ReadFormattedInput();
        var compact = CompactInput(formatted.Text);
        var reference = ReadUpstream(formatted.Text);
        VerifyInput("formatted", formatted, reference);
        VerifyInput("compact", compact, reference);
    }

    /// <summary>同梱のWindows用入力を改行や文字コードの変換前に検査する。</summary>
    static (string Text, string Hash) ReadFormattedInput() =>
        CheckInput(
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Data", "test.json")),
            4_172_062,
            "DC87DD0FB85CB6F875AC336B70FEFC1E32BB1F284C8F6E011E0CB0256F9A354D");

    /// <summary>引用符内の空白やエスケープ、数値の綴りを維持したまま測定用の入力を作る。</summary>
    static (string Text, string Hash) CompactInput(string formatted) =>
        CheckInput(
            Encoding.UTF8.GetBytes(RemoveWhitespaceBetweenTokens(formatted)),
            1_473_224,
            "01322F8B91517BD4975C4FF54C2AD13162F40EF9B95CBCFF93480AB368E7E635");

    /// <summary>引用符の直前にバックスラッシュが奇数個ある場合は、文字列の終端と見なさない。</summary>
    static string RemoveWhitespaceBetweenTokens(string input)
    {
        var compact = new StringBuilder(input.Length);
        var inString = false;
        var escaped = false;
        foreach (var character in input)
        {
            if (!inString && character is ' ' or '\t' or '\r' or '\n')
                continue;

            compact.Append(character);
            if (character == '"' && !escaped)
                inString = !inString;
            escaped = !escaped && character == '\\';
        }

        return compact.ToString();
    }

    /// <summary>既存の巨大JSON測定と同じバイト数とSHA-256を確認し、解析する文字列と実測ハッシュを返す。</summary>
    static (string Text, string Hash) CheckInput(byte[] bytes, int expectedLength, string expectedHash)
    {
        var hash = Convert.ToHexString(SHA256.HashData(bytes));
        if (bytes.Length != expectedLength || hash != expectedHash)
            throw new InvalidDataException($"Unexpected JSON input ({bytes.Length} bytes, SHA-256 {hash}).");

        return (Encoding.UTF8.GetString(bytes), hash);
    }

    /// <summary>四方式の全文消費と計時用の入口をそれぞれ照合し、入力別に結果を記録する。</summary>
    static void VerifyInput(string variant, (string Text, string Hash) input, JsonObject reference)
    {
        Console.WriteLine($"{variant} SHA-256 {input.Hash}");
        foreach (var (name, parse, parseComplete) in Methods)
        {
            CompareTrees(parseComplete(input.Text), reference);
            var nodes = CompareTrees(parse(input.Text), reference);
            Console.WriteLine($"{variant} {name} matched {nodes} nodes for {input.Text.Length} characters.");
        }
    }

    /// <summary>公開のParseは終端を要求しないので、固定上流が使うルートで残り入力を確認する。</summary>
    internal static JsonObject ReadUpstream(string input)
    {
        var parser = typeof(Json).Assembly.GetType("SpracheJson.JsonParser", throwOnError: true);
        var field = parser?.GetField("JObject", BindingFlags.Static | BindingFlags.NonPublic);
        if (field?.GetValue(null) is not Sprache.Parser<IJsonValue> root)
            throw new InvalidOperationException("Missing upstream root parser.");

        var result = root(new Sprache.Input(input));
        if (!result.WasSuccessful || !result.Remainder.AtEnd)
            throw new InvalidDataException("SpracheJson did not consume the complete input.");
        return (JsonObject)result.Value;
    }

    /// <summary>キーと要素の順序、リテラルの型・値を照合し、一致したノードの総数を返す。</summary>
    static int CompareTrees(IJsonValue actual, IJsonValue expected)
    {
        switch (actual, expected)
        {
            case (JsonObject left, JsonObject right) when left.Pairs.Keys.SequenceEqual(right.Pairs.Keys):
                return 1 + left.Pairs.Values.Zip(right.Pairs.Values, CompareTrees).Sum();
            case (JsonArray left, JsonArray right) when left.Elements.Count == right.Elements.Count:
                return 1 + left.Elements.Zip(right.Elements, CompareTrees).Sum();
            case (JsonLiteral left, JsonLiteral right)
                when left.ValueType == right.ValueType && left.Value == right.Value:
                return 1;
            default:
                throw new InvalidDataException("The result tree differs from SpracheJson.");
        }
    }
}
