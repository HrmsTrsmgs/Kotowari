using AwesomeAssertions;
using Xunit;

#if SPRACHE_JSON_REFERENCE
using IJsonValue = SpracheJson.IJsonValue;
using Json = SpracheJson.Json;
using JsonArray = SpracheJson.JsonArray;
using JsonLiteral = SpracheJson.JsonLiteral;
using JsonObject = SpracheJson.JsonObject;
using LiteralType = SpracheJson.JsonLiteralType;
using ParseException = Sprache.ParseException;
#endif

namespace Marimo.Parser.Test;

/// <summary>同じテストを固定版SpracheJsonとKotowari移植版に適用し、文法・値モデル・CLR変換の一致を確かめる。</summary>
public class Jsonのテスト
{
    // This source is compiled for both implementations; only the type aliases above differ.
    // Fixed upstream: IanWold/SpracheJson aa8092aa4f5a7f1675200ac908d20c06e285aec4.

    /// <summary>負号だけ、または指数の数字がない場合も、入力の綴りを数値として保持する。</summary>
    [Theory]
    [InlineData("-")]
    [InlineData("1e")]
    [InlineData("1e+")]
    public void 数字が不足した符号や指数部も数値として受理します(string number)
    {
        var tested = Json.Parse($"{{\"a\":{number}}}")["a"].Should().BeOfType<JsonLiteral>().Which;

        tested.ValueType.Should().Be(LiteralType.Number);
        tested.Value.Should().Be(number);
    }

    /// <summary>先頭のゼロやアラビア・インド数字を正規化せずに保持する。</summary>
    [Theory]
    [InlineData("01")]
    [InlineData("١٢")]
    public void 先頭のゼロやUnicode数字も数値の文字列として保持します(string number)
    {
        var tested = Json.Parse($"{{\"a\":{number}}}")["a"].Should().BeOfType<JsonLiteral>().Which;

        tested.ValueType.Should().Be(LiteralType.Number);
        tested.Value.Should().Be(number);
    }

    /// <summary>末尾または両方の要素が省略されても、配列は2個の数値を入力順に保持する。</summary>
    [Theory]
    [InlineData("""{"a":[1,]}""", "1", "")]
    [InlineData("""{"a":[,]}""", "", "")]
    public void 配列の省略された要素を空の数値として読み込みます(string text, string first, string second)
    {
        var array = Json.Parse(text)["a"].Should().BeOfType<JsonArray>().Which;

        array.Elements.Should().HaveCount(2);
        var firstValue = array[0].Should().BeOfType<JsonLiteral>().Which;
        firstValue.ValueType.Should().Be(LiteralType.Number);
        firstValue.Value.Should().Be(first);
        var secondValue = array[1].Should().BeOfType<JsonLiteral>().Which;
        secondValue.ValueType.Should().Be(LiteralType.Number);
        secondValue.Value.Should().Be(second);
    }

    /// <summary>最初の空オブジェクトが閉じていれば、後続の文字や別のオブジェクトは解析結果に含めない。</summary>
    [Theory]
    [InlineData("{}suffix")]
    [InlineData("{} {}")]
    public void オブジェクトの後に入力が続いても解析結果を返します(string text)
    {
        Json.Parse(text).Pairs.Should().BeEmpty();
    }

    /// <summary>引用符内の生の改行を、空白として捨てず文字列値に残す。</summary>
    [Fact]
    public void 引用符内の改行を文字列として保持します()
    {
        var tested = Json.Parse("{\"a\":\"\n\"}")["a"].Should().BeOfType<JsonLiteral>().Which;

        tested.ValueType.Should().Be(LiteralType.String);
        tested.Value.Should().Be("\n");
    }

    /// <summary>値の引用符の間が空なら、nullではなく空の文字列値を返す。</summary>
    [Fact]
    public void 空文字列の値を読み込みます()
    {
        var tested = Json.Parse("""{"a":""}""")["a"].Should().BeOfType<JsonLiteral>().Which;

        tested.ValueType.Should().Be(LiteralType.String);
        tested.Value.Should().BeEmpty();
    }

    /// <summary>配列だけの文書はオブジェクト用の解析入口では成功しない。</summary>
    [Fact]
    public void ルートの配列を拒否します()
    {
        var parse = () => Json.Parse("[]");

        parse.Should().Throw<Exception>();
    }

    /// <summary>スラッシュやUnicodeコードをバックスラッシュで表した入力を拒否する。</summary>
    [Theory]
    [InlineData("""{"a":"\/"}""")]
    [InlineData("""{"a":"\u0061"}""")]
    public void 未対応のスラッシュとUnicodeのエスケープを拒否します(string text)
    {
        var parse = () => Json.Parse(text);

        parse.Should().Throw<Exception>();
    }

    /// <summary>同じ名前を2回含むオブジェクトを黙って上書きせず拒否する。</summary>
    [Fact]
    public void 重複したキーを持つオブジェクトを拒否します()
    {
        var parse = () => Json.Parse("""{"a":1,"a":2}""");

        parse.Should().Throw<Exception>();
    }

    /// <summary>文字列の取得・表示は非エスケープで、JSON出力だけが引用符とエスケープを付ける。</summary>
    [Theory]
    [InlineData("/\"\\\b\f\n\r\t", "\"\\/\\\"\\\\\\b\\f\\n\\r\\t\"")]
    [InlineData(null, "\"\"")]
    public void 文字列リテラルは文字列で取得しJSONではエスケープします(string? text, string json)
    {
        var tested = text is null
            ? new JsonLiteral("", LiteralType.String) { Value = null }
            : new JsonLiteral(text, LiteralType.String);

        if (text is null) tested.Get().Should().BeNull();
        else tested.Get().Should().BeOfType<string>().Which.Should().Be(text);
        tested.ToString().Should().Be(text ?? "");
        tested.ToJson().Should().Be(json);
    }

    /// <summary>数値の取得はdoubleだが、表示とJSON出力には保存した文字列を使う。</summary>
    [Theory]
    [InlineData("12", 12d)]
    [InlineData(null, 0d)]
    public void 数値リテラルはdoubleで取得し元の文字列表現を返します(string? text, double number)
    {
        var tested = text is null
            ? new JsonLiteral("", LiteralType.Number) { Value = null }
            : new JsonLiteral(text, LiteralType.Number);

        tested.Get().Should().BeOfType<double>().Which.Should().Be(number);
        tested.ToString().Should().Be(text ?? "");
        tested.ToJson().Should().Be(text ?? "");
    }

    /// <summary>真偽値を取得するとboolになり、表示とJSON出力では元の綴りを保持する。</summary>
    [Theory]
    [InlineData("TRUE", true)]
    [InlineData("false", false)]
    [InlineData(null, false)]
    public void 真偽値リテラルはboolで取得し元の文字列表現を返します(string? text, bool boolean)
    {
        var tested = text is null
            ? new JsonLiteral("", LiteralType.Boolean) { Value = null }
            : new JsonLiteral(text, LiteralType.Boolean);

        tested.Get().Should().BeOfType<bool>().Which.Should().Be(boolean);
        tested.ToString().Should().Be(text ?? "");
        tested.ToJson().Should().Be(text ?? "");
    }

    /// <summary>nullリテラルのCLR値、表示文字列、JSON出力を区別する。</summary>
    [Fact]
    public void Nullリテラルはnullで取得し空の表示文字列とnullのJSON表現を返します()
    {
        var tested = new JsonLiteral("", LiteralType.Null) { Value = null };

        tested.Get().Should().BeNull();
        tested.ToString().Should().BeEmpty();
        tested.ToJson().Should().Be("null");
    }

    /// <summary>配列を含むオブジェクトのJSON出力で、要素の順序と改行・インデントを維持する。</summary>
    [Fact]
    public void ネストしたオブジェクトと配列をJSON文字列へ戻します()
    {
        const string text = """{"a":[1,"b"]}""";

        Json.Parse(text).ToJson().Should().Be(
            "{\r\n\t\"a\": [\r\n\t\t1,\r\n\t\t\"b\"\r\n\t]\r\n}");
    }

    /// <summary>メンバーも要素もないコンテナーの文字列化は、比較する両実装で失敗する。</summary>
    [Fact]
    public void 空コンテナーのJSON文字列生成には対応しません()
    {
        var objectError = Record.Exception(() => new JsonObject().ToJson());
        var arrayError = Record.Exception(() => new JsonArray().ToJson());

        objectError.Should().NotBeNull();
        arrayError.Should().NotBeNull();
    }

    /// <summary>インターフェース経由の位置指定で、既存の配列要素とオブジェクトの値だけを置換する。</summary>
    [Fact]
    public void インデクサーで既存の配列要素とオブジェクトの値を置換します()
    {
#pragma warning disable CA1859 // Exercise the public interface call site for both implementations.
        IJsonValue tested = Json.Parse("""{"a":[1],"b":"before"}""");
#pragma warning restore CA1859
        tested["a"][0] = new JsonLiteral("2", LiteralType.Number);
        tested[1] = new JsonLiteral("after", LiteralType.String);

        tested.Should().BeOfType<JsonObject>().Which.Pairs.Should().HaveCount(2);
        var array = tested["a"].Should().BeOfType<JsonArray>().Which;
        array.Elements.Should().ContainSingle();
        var number = array[0].Should().BeOfType<JsonLiteral>().Which;
        number.ValueType.Should().Be(LiteralType.Number);
        number.Value.Should().Be("2");
        var text = tested["b"].Should().BeOfType<JsonLiteral>().Which;
        text.ValueType.Should().Be(LiteralType.String);
        text.Value.Should().Be("after");
    }

    /// <summary>数値リテラルと数値配列は、いずれもdoubleとして対応付けられる。</summary>
    [Fact]
    public void 数値をdoubleとその配列へマップします()
    {
        Json.Map<double>(new JsonLiteral("12", LiteralType.Number)).Should().Be(12d);
        Json.Map<double[]>(Json.Parse("""{"a":[12,3]}""")["a"]).Should().Equal(12d, 3d);
    }

    /// <summary>整数として表記した入力でも、マッピングはdoubleからintへ暗黙変換しない。</summary>
    [Fact]
    public void 数値をintへ自動変換してマップしません()
    {
        var map = () => Json.Map<int>(new JsonLiteral("12", LiteralType.Number));

        map.Should().Throw<ArgumentException>();
    }

    /// <summary>トップレベルの変換結果がnullなら、変換先がstringでも例外になる。</summary>
    [Fact]
    public void 参照型へのマッピングでもnullは返せません()
    {
        var map = () => Json.Map<string>(new JsonLiteral("", LiteralType.Null) { Value = null });

        map.Should().Throw<ArgumentException>();
    }

    /// <summary>解析済みの値と文字列からの変換の両方で、同名の公開プロパティとフィールドが設定される。</summary>
    [Fact]
    public void オブジェクトを公開プロパティとフィールドへマップします()
    {
        const string text = """{"Name":"sample","Count":12,"Marker":"field"}""";
        var mapped = Json.Map<MappingSample>(Json.Parse(text));
        var deserialized = Json.Deserialize<MappingSample>(text);

        mapped.Should().BeEquivalentTo(new MappingSample { Name = "sample", Count = 12, Marker = "field" });
        deserialized.Should().BeEquivalentTo(mapped);
    }

    /// <summary>サポートするCLR値とJSON値について、引用符・改行・インデントを含む出力を確認する。</summary>
    [Fact]
    public void CLR値とJSON値をシリアライズします()
    {
        double[] numbers = [12d, 3d];

        Json.Serialize("a/b").Should().Be("\"a\\/b\"");
        Json.Serialize(12d).Should().Be("12");
        Json.Serialize(true).Should().Be("true");
        Json.Serialize(false).Should().Be("false");
        Json.Serialize<object?>(null).Should().Be("null");
        Json.Serialize(numbers).Should().Be("[\r\n\t12,\r\n\t3\r\n]");
        Json.Serialize(Json.Parse("""{"a":12}""")).Should().Be("{\r\n\t\"a\": 12\r\n}");
    }

    /// <summary>CLRオブジェクトの文字列化で、公開プロパティに続いてフィールドの値も出力する。</summary>
    [Fact]
    public void CLRオブジェクトのプロパティとフィールドをシリアライズします()
    {
        var sample = new MappingSample { Name = "sample", Count = 12, Marker = "field" };

        Json.Serialize(sample).Should().Be(
            "{\r\n\t\"Name\": \"sample\",\r\n\t\"Count\": 12,\r\n\t\"Marker\": \"field\"\r\n}");
    }

    /// <summary>intをプリミティブ値として文字列化しようとすると例外になる。</summary>
    [Fact]
    public void 整数のシリアライズには対応しません()
    {
        var serialize = () => Json.Serialize(12);

        serialize.Should().Throw<ArgumentException>();
    }

    /// <summary>ASCIIと日本語を含むネストした値を、配列順・リテラルの型と値まで照合する。</summary>
    [Fact]
    public void ASCIIとBMPを含むネストしたJSONを期待した値へ解析します()
    {
        const string text = """{"ascii":"plain","名前":"éあ","nested":{"values":[12,true,false,null,{"文字":"中"}]}}""";

        var tested = Json.Parse(text);

        tested.Should().BeEquivalentTo(new JsonObject
        {
            Pairs =
            {
                ["ascii"] = new JsonLiteral("plain", LiteralType.String),
                ["名前"] = new JsonLiteral("éあ", LiteralType.String),
                ["nested"] = new JsonObject
                {
                    Pairs =
                    {
                        ["values"] = new JsonArray
                        {
                            Elements =
                            [
                                new JsonLiteral("12", LiteralType.Number),
                                new JsonLiteral("true", LiteralType.Boolean),
                                new JsonLiteral("false", LiteralType.Boolean),
                                new JsonLiteral("", LiteralType.Null) { Value = null },
                                new JsonObject
                                {
                                    Pairs = { ["文字"] = new JsonLiteral("中", LiteralType.String) }
                                }
                            ]
                        }
                    }
                }
            }
        }, it => it.PreferringRuntimeMemberTypes().WithStrictOrdering());
    }

    /// <summary>空入力または閉じていないオブジェクトでは解析例外を返す。</summary>
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    public void 空入力と不正オブジェクトはParseExceptionになります(string text)
    {
        var parse = () => Json.Parse(text);

        parse.Should().Throw<ParseException>();
    }

    /// <summary>空の波括弧はメンバー0件のオブジェクトになる。</summary>
    [Fact]
    public void 空のオブジェクトを識別します()
    {
        var result = Json.Parse("{}");

        result.Pairs.Should().BeEmpty();
    }

    /// <summary>1組のキーと数値を読んだ結果は、そのキーでリテラルを取得できる。</summary>
    [Fact]
    public void オブジェクトの中身の値を識別します()
    {
        var result = Json.Parse(@"{""a"":1}");

        result.Pairs.Should().ContainSingle();
        var value = result["a"];
        value.Should().BeOfType<JsonLiteral>();
    }
    /// <summary>2組のキーと値は、両方とも独立したメンバーとして取得できる。</summary>
    [Fact]
    public void オブジェクトの中身は複数持てます()
    {
        var result = Json.Parse(@"{""a"":1,""b"":2}");

        result.Pairs.Count.Should().Be(2);
        var value = result["a"];
        value.Should().BeOfType<JsonLiteral>();
        var value2 = result["b"];
        value2.Should().BeOfType<JsonLiteral>();
    }

    /// <summary>負数の先頭の負号を数値リテラルの綴りに残す。</summary>
    [Fact]
    public void 数値はマイナスを識別します()
    {
        var result = Json.Parse(@"{""a"":-1}");

        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Number);
        value.Value.Should().Be("-1");
    }

    /// <summary>複数の数字を別々の値ではなく、1個の数値リテラルにまとめる。</summary>
    [Fact]
    public void 数値は複数桁を識別します()
    {
        var result = Json.Parse(@"{""a"":123}");

        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Number);
        value.Value.Should().Be("123");
    }

    /// <summary>十進の全10種類の数字を入力順に保持する。</summary>
    [Fact]
    public void 数値は0から9を識別します()
    {
        var result = Json.Parse(@"{""a"":1234567890}");

        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Number);
        value.Value.Should().Be("1234567890");
    }

    /// <summary>整数部と小数部を小数点でつないだ文字列を保持する。</summary>
    [Fact]
    public void 数値は小数を識別します()
    {
        var result = Json.Parse(@"{""a"":1.2}");

        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Number);
        value.Value.Should().Be("1.2");
    }

    /// <summary>小数点より後ろの複数桁を切り捨てずに保持する。</summary>
    [Fact]
    public void 数値は小数点以下複数桁を識別します()
    {
        var result = Json.Parse(@"{""a"":1.234}");

        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Number);
        value.Value.Should().Be("1.234");
    }

    /// <summary>整数部が空でも小数点から始まる数値の綴りを受理する。</summary>
    [Fact]
    public void 整数部の数字がない小数を受理します()
    {
        ((JsonLiteral)Json.Parse(@"{""a"":.1}")["a"]).Value.Should().Be(".1");
    }

    /// <summary>小数点の後ろが空でも、入力末尾の小数点まで保持する。</summary>
    [Fact]
    public void 小数部の数字がなくても受理します()
    {
        ((JsonLiteral)Json.Parse(@"{""a"":0.}")["a"]).Value.Should().Be("0.");
    }

    /// <summary>指数記号に続く数字を数値の一部として保持する。</summary>
    [Fact]
    public void 数値は指数部を識別します()
    {
        var result = Json.Parse(@"{""a"":1e0}");
        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Number);
        value.Value.Should().Be("1e0");
    }

    /// <summary>指数記号は大文字と小文字を受理し、入力時の文字を保持する。</summary>
    [Fact]
    public void 数値の指数部Eは大文字でも小文字でも識別します()
    {
        var lower = (JsonLiteral)Json.Parse(@"{""a"":1e0}")["a"];
        var upper = (JsonLiteral)Json.Parse(@"{""a"":1E0}")["a"];

        lower.Value.Should().Be("1e0");
        upper.Value.Should().Be("1E0");
    }

    /// <summary>指数記号の直後の正号を保持する。</summary>
    [Fact]
    public void 数値の指数部のプラスを識別します()
    {
        var result = Json.Parse(@"{""a"":1e+0}");
        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Number);
        value.Value.Should().Be("1e+0");
    }

    /// <summary>指数記号の直後の負号を保持する。</summary>
    [Fact]
    public void 数値の指数部のマイナスを識別します()
    {
        var result = Json.Parse(@"{""a"":1e-0}");
        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Number);
        value.Value.Should().Be("1e-0");
    }
    /// <summary>指数部が2桁でも、両方の数字を同じ数値に含める。</summary>
    [Fact]
    public void 数値の指数部の複数の数字を識別します()
    {
        var result = Json.Parse(@"{""a"":1e+10}");
        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Number);
        value.Value.Should().Be("1e+10");
    }

    /// <summary>指数の数字の後ろに符号が残るオブジェクトは解析に失敗する。</summary>
    [Fact]
    public void 数値の指数部のプラスマイナスが数字の後だと認識しません()
    {
        Assert.Throws<ParseException>(
            () => Json.Parse(@"{""a"":e10+}"));
    }
    /// <summary>指数記号の前に正号があるオブジェクトは解析に失敗する。</summary>
    [Fact]
    public void 数値の指数部のプラスマイナスがeの前だと認識しません()
    {
        Assert.Throws<ParseException>(
            () => Json.Parse(@"{""a"":+e10}"));
    }

    /// <summary>キーに続く値が省略された場合、空文字列を持つ数値リテラルになる。</summary>
    [Fact]
    public void 値の省略を空の数値として読み込みます()
    {
        var tested = (JsonLiteral)Json.Parse(@"{""a"":}")["a"];

        tested.ValueType.Should().Be(LiteralType.Number);
        tested.Value.Should().BeEmpty();
    }

    /// <summary>キーまたは文字列値の閉じ引用符がない入力は解析例外で終了する。</summary>
    [Theory]
    [InlineData("{\"key")]
    [InlineData("{\"key\":\"value")]
    public void 閉じ引用符のないキーや文字列値はParseExceptionになります(string text)
    {
        var parse = () => Json.Parse(text);

        parse.Should().Throw<ParseException>();
    }

    /// <summary>空文字列を値には使えるが、キーとしては解析できない。</summary>
    [Fact]
    public void 空文字列のキーを拒否します()
    {
        var parse = () => Json.Parse("""{"":""}""");

        parse.Should().Throw<ParseException>();
    }

    /// <summary>引用符付きの値は引用符を含まない文字列リテラルになる。</summary>
    [Fact]
    public void 文字列の値を識別します()
    {
        var result = Json.Parse(@"{""a"":""b""}");

        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.String);
        value.Value.Should().Be("b");
    }

    /// <summary>キーの両端の引用符内にある空白をそのまま保持します。</summary>
    [Fact]
    public void キーの内部空白を保持します()
    {
        var tested = Json.Parse("""{" a b ":1}""")[" a b "]
            .Should().BeOfType<JsonLiteral>().Which;

        tested.Value.Should().Be("1");
    }

    /// <summary>複数の文字が元の順序で1つの文字列値になる。</summary>
    [Fact]
    public void 文字列の複数文字を識別します()
    {
        var result = Json.Parse(@"{""a"":""bc""}");

        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.String);
        value.Value.Should().Be("bc");
    }

    /// <summary>キーに含まれる対応済みのエスケープを復号した名前で値を取り出せる。</summary>
    [Fact]
    public void キーのエスケープ文字を識別します()
    {
        var result = Json.Parse("{\"\\\\\\\"\\b\\f\\n\\r\\t\":1}");

        result["\\\"\b\f\n\r\t"].Should().BeOfType<JsonLiteral>().Which.Value.Should().Be("1");
    }

    /// <summary>文字列値ではエスケープした引用符や制御文字を復号した値が得られる。</summary>
    [Fact]
    public void 文字列のエスケープ文字を識別します()
    {
        var result = Json.Parse("{\"a\":\"\\\\\\\"\\b\\f\\n\\r\\t\"}");

        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.String);
        value.Value.Should().Be("\\\"\b\f\n\r\t");
    }
    /// <summary>真のキーワードは文字列型ではなく真偽値型のリテラルになる。</summary>
    [Fact]
    public void 真偽値の値を識別します()
    {
        var result = Json.Parse(@"{""a"":true}");

        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Boolean);
        value.Value.Should().Be("true");
    }

    /// <summary>同一オブジェクト内の真と偽を別々の真偽値リテラルとして保持する。</summary>
    [Fact]
    public void 真偽値はtrueとfalseが可能です()
    {
        var result = Json.Parse(@"{""a"":true,""b"":false}");

        result.Pairs.Count.Should().Be(2);
        var trueValue = (JsonLiteral)result["a"];
        trueValue.ValueType.Should().Be(LiteralType.Boolean);
        trueValue.Value.Should().Be("true");
        var falseValue = (JsonLiteral)result["b"];
        falseValue.ValueType.Should().Be(LiteralType.Boolean);
        falseValue.Value.Should().Be("false");
    }

    /// <summary>大文字で記した真偽値も受理し、その綴りを保持する。</summary>
    [Fact]
    public void 真偽値は大文字と小文字を区別せずに識別します()
    {
        var result = Json.Parse(@"{""a"":TRUE,""b"":FALSE}");

        result.Pairs.Count.Should().Be(2);
        var trueValue = (JsonLiteral)result["a"];
        trueValue.ValueType.Should().Be(LiteralType.Boolean);
        trueValue.Value.Should().Be("TRUE");
        var falseValue = (JsonLiteral)result["b"];
        falseValue.ValueType.Should().Be(LiteralType.Boolean);
        falseValue.Value.Should().Be("FALSE");
    }
    /// <summary>nullキーワードはCLRのnull値を持つ専用種別のリテラルになる。</summary>
    [Fact]
    public void Nullの値を識別します()
    {
        var result = Json.Parse(@"{""a"":null}");

        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Null);
        value.Value.Should().BeNull();
    }

    /// <summary>大文字のNULLも小文字と同じnullリテラルになる。</summary>
    [Fact]
    public void Nullの値の識別は大文字小文字を区別しません()
    {
        var result = Json.Parse(@"{""a"":NULL}");

        result.Pairs.Should().ContainSingle();
        var value = (JsonLiteral)result["a"];
        value.ValueType.Should().Be(LiteralType.Null);
        value.Value.Should().BeNull();
    }
    /// <summary>キーの値を角括弧で囲むと、配列として取得できる。</summary>
    [Fact]
    public void オブジェクトの中身の配列を識別します()
    {
        var result = Json.Parse(@"{""a"":[]}");

        result.Pairs.Should().ContainSingle();
        var value = result["a"];
        value.Should().BeOfType<JsonArray>();
    }

    /// <summary>要素を記していない角括弧は、内側の空白によらず空の数値1個を含む配列になる。</summary>
    [Theory]
    [InlineData("""{"a":[]}""")]
    [InlineData("""{"a":[ ]}""")]
    public void 空の配列を空の数値一要素として読み込みます(string text)
    {
        var array = (JsonArray)Json.Parse(text)["a"];

        array.Elements.Should().ContainSingle();
        ((JsonLiteral)array[0]).ValueType.Should().Be(LiteralType.Number);
        ((JsonLiteral)array[0]).Value.Should().BeEmpty();
    }

    /// <summary>配列に1個の数値を指定すると、要素位置0にリテラルが入る。</summary>
    [Fact]
    public void オブジェクトの中身の配列の中身を識別します()
    {
        var result = Json.Parse(@"{""a"":[1]}");

        result.Pairs.Should().ContainSingle();
        var array = (JsonArray)result["a"];
        array.Elements.Should().ContainSingle();
        array.Elements[0].Should().BeOfType<JsonLiteral>();
    }
    /// <summary>カンマで区切った2個の数値は別々の配列要素になる。</summary>
    [Fact]
    public void 配列は複数の要素を持ちます()
    {
        var result = Json.Parse(@"{""a"":[1,2]}");

        result.Pairs.Should().ContainSingle();
        var array = (JsonArray)result["a"];
        array.Elements.Count.Should().Be(2);
        array.Elements[0].Should().BeOfType<JsonLiteral>();
        array.Elements[1].Should().BeOfType<JsonLiteral>();
    }
    /// <summary>キーの値に書いた波括弧を、入れ子のオブジェクトとして取得できる。</summary>
    [Fact]
    public void オブジェクトの中身のオブジェクトを識別します()
    {
        var result = Json.Parse(@"{""a"":{}}");

        result.Pairs.Should().ContainSingle();
        var value = result["a"];
        value.Should().BeOfType<JsonObject>();
    }

    /// <summary>文書先頭のスペースを飛ばしてオブジェクトを解析できる。</summary>
    [Fact]
    public void オブジェクトの前に空白があっても読み込みます()
        => Json.Parse(@" {}");

    /// <summary>文書先頭のタブはオブジェクトの開始を妨げない。</summary>
    [Fact]
    public void タブ記号も空白として読み飛ばします()
        => Json.Parse("\t{}");

    /// <summary>文書先頭の復帰文字を空白として読み飛ばす。</summary>
    [Fact]
    public void CR記号も空白として読み飛ばします()
        => Json.Parse("\r{}");

    /// <summary>文書先頭の改行文字を空白として読み飛ばす。</summary>
    [Fact]
    public void LF記号も空白として読み飛ばします()
        => Json.Parse("\n{}");

    /// <summary>構造記号の周囲に空白・タブ・復帰・改行を混在させても値の木は変わらない。</summary>
    [Fact]
    public void 四種類の空白が混在しても構造と値を同じように読み込みます()
    {
        const string whitespace = " \t\r\n";
        var text = $$"""
            {{whitespace}}{
                {{whitespace}}"a"{{whitespace}}:{{whitespace}}[
                    {{whitespace}}"b"{{whitespace}},{{whitespace}}12{{whitespace}},
                    {{whitespace}}true{{whitespace}},{{whitespace}}null{{whitespace}}
                ]{{whitespace}}
            }
            """;

        Json.Parse(text).Should().BeEquivalentTo(
            Json.Parse("""{"a":["b",12,true,null]}"""),
            it => it.PreferringRuntimeMemberTypes().WithStrictOrdering());
    }

    /// <summary>垂直タブ、改ページ、改行しない空白の各文字の後ろで空オブジェクトを読める。</summary>
    [Theory]
    [InlineData('\v')]
    [InlineData('\f')]
    [InlineData('\u00a0')]
    public void Unicodeの空白を読み飛ばします(char character)
    {
        Json.Parse($"{character}{{}}").Pairs.Should().BeEmpty();
    }

    /// <summary>先頭のNULは空白として扱わず解析例外になる。</summary>
    [Fact]
    public void NUL文字を空白として読み飛ばしません()
    {
        var parse = () => Json.Parse("\0{}");

        parse.Should().Throw<ParseException>();
    }

    /// <summary>空白をすべて読み飛ばした後にオブジェクトがなければ解析に失敗する。</summary>
    [Fact]
    public void 空白だけの入力はParseExceptionになります()
    {
        var parse = () => Json.Parse(" \t\r\n");

        parse.Should().Throw<ParseException>();
    }

    /// <summary>空オブジェクトの閉じ波括弧の前にスペースがあっても成功する。</summary>
    [Fact]
    public void オブジェクト終了の前に空白があっても読み込みます()
        => Json.Parse(@"{ }");
    /// <summary>コロンと配列の開始記号の間にスペースがあっても成功する。</summary>
    [Fact]
    public void 配列の前に空白があっても読み込みます()
        => Json.Parse(@"{""a"": []}");
    /// <summary>キーの閉じ引用符とコロンの間にスペースがあっても成功する。</summary>
    [Fact]
    public void オブジェクト区切りのコロンの前に空白があっても読み込みます()
        => Json.Parse(@"{""a"" :1}");

    /// <summary>メンバーの値と次のカンマの間にスペースがあっても成功する。</summary>
    [Fact]
    public void オブジェクト区切りのカンマの前に空白があっても読み込みます()
        => Json.Parse(@"{""a"":1 ,""b"":1}");

    /// <summary>配列要素と次のカンマの間にスペースがあっても成功する。</summary>
    [Fact]
    public void 配列区切りのカンマの前に空白があっても読み込みます()
        => Json.Parse(@"{""a"":[1 ,2]}");

    /// <summary>キーのコロンとnullキーワードの間にスペースがあっても成功する。</summary>
    [Fact]
    public void Nullの前に空白があっても読み込みます()
        => Json.Parse(@"{""a"": null}");

    /// <summary>キーのコロンと真偽値の間にスペースがあっても成功する。</summary>
    [Fact]
    public void 真偽値の前に空白があっても読み込みます()
        => Json.Parse(@"{""a"": true}");

    /// <summary>キーのコロンと数値の間にスペースがあっても成功する。</summary>
    [Fact]
    public void 数値の前に空白があっても読み込みます()
        => Json.Parse(@"{""a"": 1}");

    /// <summary>負号とその数字をスペースで分断すると解析に失敗する。</summary>
    [Fact]
    public void 符号と数字の間に空白があったら読み込みません()
    {
        Assert.Throws<ParseException>(
            () => Json.Parse(@"{""a"":- 1}"));
    }

    /// <summary>スペースで隔てた2個の数字を1個の数値として解析できない。</summary>
    [Fact]
    public void 数字と数字の間に空白があったら読み込みません()
    {
        Assert.Throws<ParseException>(
            () => Json.Parse(@"{""a"":1 0}"));
    }

    /// <summary>整数部と小数点の間にスペースが入ると解析に失敗する。</summary>
    [Fact]
    public void 小数点の前に空白があったら読み込みません()
    {
        Assert.Throws<ParseException>(
            () => Json.Parse(@"{""a"":1 .}"));
    }

    /// <summary>小数点と小数部の数字の間にスペースが入ると解析に失敗する。</summary>
    [Fact]
    public void 少数部の前に空白があったら読み込みません()
    {
        Assert.Throws<ParseException>(
            () => Json.Parse(@"{""a"":1. 0}"));
    }

    /// <summary>仮数と指数記号の間にスペースが入ると解析に失敗する。</summary>
    [Fact]
    public void 指数部の前に空白があったら読み込みません()
    {
        Assert.Throws<ParseException>(
            () => Json.Parse(@"{""a"":1.0 e}"));
    }

    /// <summary>指数記号と指数の正号の間にスペースが入ると解析に失敗する。</summary>
    [Fact]
    public void 指数部の符号の前に空白があったら読み込みません()
    {
        Assert.Throws<ParseException>(
            () => Json.Parse(@"{""a"":1.0e +}"));
    }

    /// <summary>指数の正号と数字の間にスペースが入ると解析に失敗する。</summary>
    [Fact]
    public void 指数部の数字の前に空白があったら読み込みません()
    {
        Assert.Throws<ParseException>(
            () => Json.Parse(@"{""a"":1.0e+ 1}"));
    }

    /// <summary>コロンの後ろにスペースがあっても引用符付きの値を解析できる。</summary>
    [Fact]
    public void 文字列の前に空白があっても読み込みます()
        => Json.Parse(@"{""a"": ""b""}");

    /// <summary>引用符の内側にある前後のスペースは文字列値に残る。</summary>
    [Fact]
    public void 文字列の中の空白は文字列として読み込みます()
    {
        var result = Json.Parse(@"{""a"":"" b ""}");

        result.Pairs.Should().ContainSingle();
        var str = (JsonLiteral)result["a"];
        str.Value.Should().Be(@" b ");
    }
}
