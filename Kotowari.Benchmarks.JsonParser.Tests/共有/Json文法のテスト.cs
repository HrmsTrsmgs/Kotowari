using AwesomeAssertions;
using Xunit;
using static Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有.Jsonリテラルの準備;

namespace Marimo.Kotowari.Benchmarks.JsonParser.Tests.共有;

/// <summary>JSONオブジェクトの構文と解析結果を確かめる。</summary>
public partial class Jsonのテスト
{
    /// <summary>最初の空オブジェクトを閉じた後の文字は解析結果に含めない。</summary>
    [Fact]
    public void オブジェクトの後に文字が続いても解析結果を返します()
    {
        Json.Parse("{}suffix").Pairs.Should().BeEmpty();
    }

    /// <summary>二つのオブジェクトが続く入力から先頭のオブジェクトだけを読む。</summary>
    [Fact]
    public void 二つのオブジェクトが続くと先頭のオブジェクトを読み込みます()
    {
        var tested = Json.Parse("""{"first":1} {"last":2}""");

        リテラルを照合する(単一メンバーを取得する(tested, "first"), LiteralType.Number, "1");
    }

    /// <summary>配列だけの文書はオブジェクト用の解析入口では成功しない。</summary>
    [Fact]
    public void ルートの配列を拒否します()
    {
        var parse = () => Json.Parse("[]");

        parse.Should().Throw<Exception>();
    }

    /// <summary>同じ名前を2回含むオブジェクトを黙って上書きせず拒否する。</summary>
    [Fact]
    public void 重複したキーを持つオブジェクトを拒否します()
    {
        var parse = () => Json.Parse("""{"a":1,"a":2}""");

        parse.Should().Throw<Exception>();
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

    /// <summary>空の波括弧は、内側に空白があってもメンバー0件のオブジェクトになる。</summary>
    [Theory]
    [InlineData("{}")]
    [InlineData("{ }")]
    public void 空のオブジェクトを識別します(string text)
    {
        Json.Parse(text).Pairs.Should().BeEmpty();
    }

    /// <summary>キーとコロンの境界に空白があっても、1個の数値メンバーを読む。</summary>
    [Theory]
    [InlineData("""{"a":1}""")]
    [InlineData("""{"a" :1}""")]
    public void オブジェクトの中身の値を識別します(string text)
    {
        var tested = Json.Parse(text);

        リテラルを照合する(単一メンバーを取得する(tested, "a"), LiteralType.Number, "1");
    }

    /// <summary>カンマの前の空白によらず、2組のキーと数値を入力順に持つ。</summary>
    [Theory]
    [InlineData("""{"a":1,"b":2}""", "2")]
    [InlineData("""{"a":1 ,"b":1}""", "1")]
    public void オブジェクトの中身は複数持てます(string text, string second)
    {
        var tested = Json.Parse(text);

        tested.Pairs.Keys.Should().Equal("a", "b");
        リテラルを照合する(tested["a"], LiteralType.Number, "1");
        リテラルを照合する(tested["b"], LiteralType.Number, second);
    }

    /// <summary>角括弧で囲まれた値が配列になり、数値を記さない場合は空の数値1個を持つ。</summary>
    [Theory]
    [InlineData("""{"a":[]}""")]
    [InlineData("""{"a":[ ]}""")]
    [InlineData("""{"a": []}""")]
    public void 空の配列を空の数値一要素として読み込みます(string text)
    {
        var tested = Json.Parse(text);

        var array = 単一メンバーを取得する(tested, "a").Should().BeOfType<JsonArray>().Which;
        array.Elements.Should().ContainSingle();
        リテラルを照合する(array[0], LiteralType.Number, "");
    }

    /// <summary>配列に数値を1個指定すると、その1個を先頭の要素に持つ。</summary>
    [Fact]
    public void オブジェクトの中身の配列の中身を識別します()
    {
        var tested = Json.Parse("""{"a":[1]}""");

        var array = 単一メンバーを取得する(tested, "a").Should().BeOfType<JsonArray>().Which;
        リテラルを照合する(array.Elements.Should().ContainSingle().Which, LiteralType.Number, "1");
    }

    /// <summary>カンマで区切った数値と省略された値を、別々の数値リテラルとして入力順に持つ。</summary>
    [Theory]
    [InlineData("""{"a":[1,2]}""", "1", "2")]
    [InlineData("""{"a":[1 ,2]}""", "1", "2")]
    [InlineData("""{"a":[1,]}""", "1", "")]
    [InlineData("""{"a":[,]}""", "", "")]
    public void 配列は複数の数値要素を入力順に持ちます(string text, string first, string second)
    {
        var tested = Json.Parse(text);

        var array = 単一メンバーを取得する(tested, "a").Should().BeOfType<JsonArray>().Which;
        array.Elements.Should().HaveCount(2);
        リテラルを照合する(array[0], LiteralType.Number, first);
        リテラルを照合する(array[1], LiteralType.Number, second);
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

    /// <summary>ASCIIと日本語を含むネストした値を、配列順・リテラルの型と値まで照合する。</summary>
    [Fact]
    public void ASCIIとBMPを含むネストしたJSONを期待した値へ解析します()
    {
        const string text = """{"ascii":"plain","名前":"éあ","nested":{"values":[12,true,false,null,{"文字":"中"}]}}""";

        var tested = Json.Parse(text);

        tested.Should().BeEquivalentTo(
            new JsonObject
            {
                Pairs =
                {
                    ["ascii"] = new JsonLiteral("plain", LiteralType.String),
                    ["名前"] = new JsonLiteral("éあ", LiteralType.String),
                    ["nested"] =
                        new JsonObject
                        {
                            Pairs =
                            {
                                ["values"] =
                                    new JsonArray
                                    {
                                        Elements =
                                            [
                                                new JsonLiteral("12", LiteralType.Number),
                                                new JsonLiteral("true", LiteralType.Boolean),
                                                new JsonLiteral("false", LiteralType.Boolean),
                                                ArrangeLiteral(null, LiteralType.Null),
                                                new JsonObject
                                                {
                                                    Pairs = { ["文字"] = new JsonLiteral("中", LiteralType.String) }
                                                }
                                            ]
                                    }
                            }
                        }
                }
            },
            it => it.PreferringRuntimeMemberTypes().WithStrictOrdering());
    }

    /// <summary>数値は手前の空白を除き、欠けている数字を補わず入力時の綴りを保持する。</summary>
    [Theory]
    [InlineData("-1", "-1")]
    [InlineData("123", "123")]
    [InlineData("1234567890", "1234567890")]
    [InlineData("01", "01")]
    [InlineData("١٢", "١٢")]
    [InlineData("1.2", "1.2")]
    [InlineData("1.234", "1.234")]
    [InlineData(".1", ".1")]
    [InlineData("0.", "0.")]
    [InlineData("1e0", "1e0")]
    [InlineData("1E0", "1E0")]
    [InlineData("1e+0", "1e+0")]
    [InlineData("1e-0", "1e-0")]
    [InlineData("1e+10", "1e+10")]
    [InlineData("-", "-")]
    [InlineData("1e", "1e")]
    [InlineData("1e+", "1e+")]
    [InlineData(" 1", "1")]
    [InlineData("", "")]
    public void 数値を指定した綴りで読み込みます(string input, string spelling)
    {
        var tested = Json.Parse(ArrangeObjectWithNumber(input));

        リテラルを照合する(単一メンバーを取得する(tested, "a"), LiteralType.Number, spelling);
    }

    /// <summary>数値の途中に入った空白と、指数内の誤った位置にある符号を拒否する。</summary>
    [Theory]
    [InlineData("- 1")]
    [InlineData("1 0")]
    [InlineData("1 .")]
    [InlineData("1. 0")]
    [InlineData("1.0 e")]
    [InlineData("1.0e +")]
    [InlineData("1.0e+ 1")]
    [InlineData("e10+")]
    [InlineData("+e10")]
    public void 数値の構成要素を分断する空白や誤った位置の指数符号を拒否します(string input)
    {
        var text = ArrangeObjectWithNumber(input);

        Assert.Throws<ParseException>(() => Json.Parse(text));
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

    /// <summary>キーの両端の引用符内にある空白をそのまま保持します。</summary>
    [Fact]
    public void キーの内部空白を保持します()
    {
        var tested =
            Json.Parse("""{" a b ":1}""")[" a b "]
                .Should().BeOfType<JsonLiteral>().Which;

        tested.Value.Should().Be("1");
    }

    /// <summary>キーに含まれる対応済みのエスケープを復号した名前で値を取り出せる。</summary>
    [Fact]
    public void キーのエスケープ文字を識別します()
    {
        var result = Json.Parse("{\"\\\\\\\"\\b\\f\\n\\r\\t\":1}");

        result["\\\"\b\f\n\r\t"].Should().BeOfType<JsonLiteral>().Which.Value.Should().Be("1");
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

    /// <summary>コロンと引用符の間の空白は文字列値に入らない。</summary>
    [Fact]
    public void 文字列の前に空白があっても読み込みます()
    {
        var tested = Json.Parse("""{"a": "b"}""");

        リテラルを照合する(単一メンバーを取得する(tested, "a"), LiteralType.String, "b");
    }

    /// <summary>引用符の内側にある前後のスペースは文字列値に残る。</summary>
    [Fact]
    public void 文字列の中の空白は文字列として読み込みます()
    {
        var result = Json.Parse(@"{""a"":"" b ""}");

        result.Pairs.Should().ContainSingle();
        var str = (JsonLiteral)result["a"];
        str.Value.Should().Be(@" b ");
    }

    /// <summary>真のキーワードはコロンに続く空白によらず真偽値型のリテラルになる。</summary>
    [Theory]
    [InlineData("""{"a":true}""")]
    [InlineData("""{"a": true}""")]
    public void 真偽値の値を識別します(string text)
    {
        var tested = Json.Parse(text);

        リテラルを照合する(単一メンバーを取得する(tested, "a"), LiteralType.Boolean, "true");
    }

    /// <summary>大文字と小文字の両方で、真と偽を別々の真偽値リテラルとして元の綴りで保持する。</summary>
    [Theory]
    [InlineData("""{"a":true,"b":false}""", "true", "false")]
    [InlineData("""{"a":TRUE,"b":FALSE}""", "TRUE", "FALSE")]
    public void 真偽値は大文字と小文字のどちらでも元の綴りを保持します(
        string text, string trueSpelling, string falseSpelling)
    {
        var tested = Json.Parse(text);

        tested.Pairs.Keys.Should().Equal("a", "b");
        リテラルを照合する(tested["a"], LiteralType.Boolean, trueSpelling);
        リテラルを照合する(tested["b"], LiteralType.Boolean, falseSpelling);
    }

    /// <summary>nullキーワードは大文字小文字やコロンに続く空白によらず専用種別のリテラルになる。</summary>
    [Theory]
    [InlineData("""{"a":null}""")]
    [InlineData("""{"a":NULL}""")]
    [InlineData("""{"a": null}""")]
    public void Nullの値を識別します(string text)
    {
        var tested = Json.Parse(text);

        リテラルを照合する(単一メンバーを取得する(tested, "a"), LiteralType.Null, null);
    }

    /// <summary>各空白文字を文書先頭で読み飛ばし、空のオブジェクトを読める。</summary>
    [Theory]
    [InlineData(' ')]
    [InlineData('\t')]
    [InlineData('\r')]
    [InlineData('\n')]
    [InlineData('\v')]
    [InlineData('\f')]
    [InlineData('\u00a0')]
    public void 文書先頭の空白を読み飛ばします(char character)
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

    /// <summary>構造記号の周囲に空白・タブ・復帰・改行を混在させても、値と順序を読み込む。</summary>
    [Fact]
    public void 四種類の空白が混在しても構造と値を読み込みます()
    {
        var text = ArrangeFor四種類の空白が混在しても構造と値を読み込みます(whitespace: " \t\r\n");
        var expected =
            new JsonObject
            {
                Pairs =
                {
                    ["a"] =
                        new JsonArray(
                            [
                                new JsonLiteral("b", LiteralType.String),
                                new JsonLiteral("12", LiteralType.Number),
                                new JsonLiteral("true", LiteralType.Boolean),
                                ArrangeLiteral(null, LiteralType.Null)
                            ])
                }
            };

        Json.Parse(text).Should().BeEquivalentTo(
            expected,
            it => it.PreferringRuntimeMemberTypes().WithStrictOrdering());
    }

    /// <summary>オブジェクトと配列の構造記号の周囲に、指定した空白の並びを配置します。</summary>
    /// <param name="whitespace">各境界に置く空白文字の並び。</param>
    static string ArrangeFor四種類の空白が混在しても構造と値を読み込みます(string whitespace)
        => $$"""
            {{whitespace}}{
                {{whitespace}}"a"{{whitespace}}:{{whitespace}}[
                    {{whitespace}}"b"{{whitespace}},{{whitespace}}12{{whitespace}},
                    {{whitespace}}true{{whitespace}},{{whitespace}}null{{whitespace}}
                ]{{whitespace}}
            }
            """;

    /// <summary>数値を置く部分以外は固定したオブジェクト文を組み立てる。</summary>
    static string ArrangeObjectWithNumber(string input)
        => $$"""{"a":{{input}}}""";

    /// <summary>指定のキーが唯一のメンバーであることを照合し、その値を取り出す。</summary>
    static IJsonValue 単一メンバーを取得する(JsonObject parsed, string key)
    {
        parsed.Pairs.Should().ContainSingle().Which.Key.Should().Be(key);

        return parsed[key];
    }

    /// <summary>葉がリテラルであり、指定の種別と保存された値を持つことを照合する。</summary>
    static void リテラルを照合する(IJsonValue value, LiteralType type, string? spelling)
    {
        var literal = value.Should().BeOfType<JsonLiteral>().Which;

        literal.ValueType.Should().Be(type);
        literal.Value.Should().Be(spelling);
    }
}
