using Pidgin;
using Sprache;
using Superpower;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>Superpowerのコンビネーターで共通の測定入力を読み、検証用のJSONツリーを生成する。</summary>
/// <remarks>文字列のエスケープや数値文法を網羅する汎用JSONパーサーではなく、ベンチマーク入力に合わせた文法を使う。</remarks>
internal static class SuperpowerJsonParser
{
    /// <summary>前後の規則も成功する場合だけ中央の規則の値を返し、区切り文字や空白を結果に含めない。</summary>
    static TextParser<T> Between<T, U, V>(this TextParser<T> parser, TextParser<U> before, TextParser<V> after)
        => before.IgnoreThen(parser).Then(x => after.Value(x));

    /// <summary>値やオブジェクトのキーの周囲で繰り返して使う、空白1文字の規則。</summary>
    static readonly TextParser<char> WhiteSpace = Superpower.Parsers.Character.WhiteSpace;
    /// <summary>文字列とキーの開始・終了を区切る二重引用符。</summary>
    static readonly TextParser<char> Quote = Superpower.Parsers.Character.EqualTo('"');
    /// <summary>引用符またはバックスラッシュを含まない文字列を読み、外側の引用符を除く。</summary>
    static readonly TextParser<string> String =
        Superpower.Parsers.Character.Matching(BenchmarkJsonLexemes.IsStringCharacter, "string character")
            .Many().Select(string.Concat).Between(Quote, Quote);
    /// <summary>数字・符号・小数点・指数記号の1文字以上の並びを、数値に変換せず保持する。</summary>
    static readonly TextParser<string> Number =
        Superpower.Parsers.Character.Matching(BenchmarkJsonLexemes.IsNumberCharacter, "number")
            .AtLeastOnce().Select(string.Concat);
    /// <summary>文字列の内容を、型を区別できる比較用の葉ノードにする。</summary>
    static readonly TextParser<BenchmarkJson> JsonString = String.Select(x => (BenchmarkJson)new BenchmarkJsonString(x));
    /// <summary>取得した数値の字句をそのまま比較用の葉ノードにする。</summary>
    static readonly TextParser<BenchmarkJson> JsonNumber = Number.Select(x => (BenchmarkJson)new BenchmarkJsonNumber(x));
    /// <summary>小文字のtrueとfalseを読み分け、対応する真偽値ノードを返す。</summary>
    static readonly TextParser<BenchmarkJson> JsonBoolean =
        Superpower.Parsers.Span.EqualTo("true").Select(_ => (BenchmarkJson)new BenchmarkJsonBoolean(true))
            .Or(Superpower.Parsers.Span.EqualTo("false").Select(_ => (BenchmarkJson)new BenchmarkJsonBoolean(false)));
    /// <summary>小文字のnullを読み、値の不在ではなくJSONのnullノードを返す。</summary>
    static readonly TextParser<BenchmarkJson> JsonNull = Superpower.Parsers.Span.EqualTo("null").Select(_ => (BenchmarkJson)new BenchmarkJsonNull());
    /// <summary>葉の各候補に続いて配列とオブジェクトを試す。再帰規則は参照を遅延させて組み立てる。</summary>
    static readonly TextParser<BenchmarkJson> Json =
        JsonString.Or(JsonBoolean).Or(JsonNull).Or(JsonNumber)
            .Or(Superpower.Parse.Ref(
                () => JsonArray ?? throw new InvalidOperationException()))
            .Or(Superpower.Parse.Ref(
                () => JsonObject ?? throw new InvalidOperationException()));
    /// <summary>JSON値とその前後の空白を読み、値だけを残す。</summary>
    static readonly TextParser<BenchmarkJson> Value = Json.Between(WhiteSpace.Many(), WhiteSpace.Many());
    /// <summary>角括弧内のコンマ区切りの値を入力順に配列ノードへ格納する。</summary>
    static readonly TextParser<BenchmarkJson> JsonArray =
        Value.ManyDelimitedBy(Superpower.Parsers.Character.EqualTo(','))
            .Between(Superpower.Parsers.Character.EqualTo('['), Superpower.Parsers.Character.EqualTo(']'))
            .Select(xs => (BenchmarkJson)new BenchmarkJsonArray(xs.ToArray()));
    /// <summary>引用符で囲んだキーとコロンに続く値を、ひと組のメンバーとして返す。</summary>
    static readonly TextParser<KeyValuePair<string, BenchmarkJson>> Member =
        String.Between(WhiteSpace.Many(), WhiteSpace.Many())
            .Then(key => Superpower.Parsers.Character.EqualTo(':').IgnoreThen(Value)
                .Select(value => new KeyValuePair<string, BenchmarkJson>(key, value)));
    /// <summary>波括弧内のメンバーを名前で引ける辞書にまとめ、オブジェクトノードを返す。</summary>
    static readonly TextParser<BenchmarkJson> JsonObject =
        Member.ManyDelimitedBy(Superpower.Parsers.Character.EqualTo(','))
            .Between(Superpower.Parsers.Character.EqualTo('{'), Superpower.Parsers.Character.EqualTo('}'))
            .Select(xs => (BenchmarkJson)new BenchmarkJsonObject(new Dictionary<string, BenchmarkJson>(xs)));
    /// <summary>ルートに値を一つ読み、未消費の文字が残る入力を失敗とする。</summary>
    static readonly TextParser<BenchmarkJson> Document = Value.AtEnd();

    /// <summary>Superpowerの比較用文法で入力を末尾まで解析する。</summary>
    /// <param name="input">測定用JSONの全文。</param>
    /// <returns>入力に対応する比較用の値ツリー。</returns>
    public static BenchmarkJson Parse(string input) => Document.Parse(input);
}
