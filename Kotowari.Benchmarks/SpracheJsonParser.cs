using Pidgin;
using Sprache;
using Superpower;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>Spracheのコンビネーターで共通の測定入力を読み、検証用のJSONツリーを生成する。</summary>
/// <remarks>文字列のエスケープや数値文法を網羅する汎用JSONパーサーではなく、ベンチマーク入力に合わせた文法を使う。</remarks>
internal static class SpracheJsonParser
{
    /// <summary>ルートの値を読む前に消費する0個以上の空白文字。</summary>
    static readonly Sprache.Parser<IEnumerable<char>> WhiteSpaces = Sprache.Parse.WhiteSpace.Many();
    /// <summary>文字列とキーの開始・終了を区切る二重引用符。</summary>
    static readonly Sprache.Parser<char> Quote = Sprache.Parse.Char('"');
    /// <summary>引用符またはバックスラッシュを含まない文字列を読み、外側の引用符を除く。前後の空白はトークンの一部として読み捨てる。</summary>
    static readonly Sprache.Parser<string> String =
        Sprache.Parse.Char(BenchmarkJsonLexemes.IsStringCharacter, "string character")
            .Many().Text().Contained(Quote, Quote).Token();
    /// <summary>数字・符号・小数点・指数記号の1文字以上の並びを、数値に変換せず保持する。</summary>
    static readonly Sprache.Parser<string> Number =
        Sprache.Parse.Char(BenchmarkJsonLexemes.IsNumberCharacter, "number").AtLeastOnce().Text().Token();
    /// <summary>文字列の内容を、型を区別できる比較用の葉ノードにする。</summary>
    static readonly Sprache.Parser<BenchmarkJson> JsonString = String.Select(x => (BenchmarkJson)new BenchmarkJsonString(x));
    /// <summary>取得した数値の字句をそのまま比較用の葉ノードにする。</summary>
    static readonly Sprache.Parser<BenchmarkJson> JsonNumber = Number.Select(x => (BenchmarkJson)new BenchmarkJsonNumber(x));
    /// <summary>小文字のtrueとfalseを読み分け、対応する真偽値ノードを返す。</summary>
    static readonly Sprache.Parser<BenchmarkJson> JsonBoolean =
        Sprache.Parse.String("true").Select(_ => (BenchmarkJson)new BenchmarkJsonBoolean(true))
            .Or(Sprache.Parse.String("false").Select(_ => (BenchmarkJson)new BenchmarkJsonBoolean(false)));
    /// <summary>小文字のnullを読み、値の不在ではなくJSONのnullノードを返す。</summary>
    static readonly Sprache.Parser<BenchmarkJson> JsonNull = Sprache.Parse.String("null").Select(_ => (BenchmarkJson)new BenchmarkJsonNull());
    /// <summary>葉の各候補に続いて配列とオブジェクトを試す。再帰規則は参照を遅延させて組み立てる。</summary>
    static readonly Sprache.Parser<BenchmarkJson> Json =
        JsonString.Or(JsonBoolean).Or(JsonNull).Or(JsonNumber)
            .Or(Sprache.Parse.Ref(() => JsonArray)).Or(Sprache.Parse.Ref(() => JsonObject));
    /// <summary>配列要素・メンバー値・ルートから同じ値の文法を参照するための規則。</summary>
    static readonly Sprache.Parser<BenchmarkJson> Value = Json;
    /// <summary>コンマ区切りで配列要素を並べ、要素がない場合は空の列を返す。</summary>
    static readonly Sprache.Parser<IEnumerable<BenchmarkJson>> Values =
        Value.DelimitedBy(Sprache.Parse.Char(',').Token())
            .Optional().Select(xs => xs.IsDefined ? xs.Get() : []);
    /// <summary>角括弧内のコンマ区切りの値を入力順に配列ノードへ格納する。</summary>
    static readonly Sprache.Parser<BenchmarkJson> JsonArray =
        Values
            .Contained(Sprache.Parse.Char('[').Token(), Sprache.Parse.Char(']').Token())
            .Select(xs => (BenchmarkJson)new BenchmarkJsonArray(xs.ToArray()));
    /// <summary>引用符で囲んだキーとコロンに続く値を、ひと組のメンバーとして返す。</summary>
    static readonly Sprache.Parser<KeyValuePair<string, BenchmarkJson>> Member =
        from key in String
        from colon in Sprache.Parse.Char(':').Token()
        from value in Value
        select new KeyValuePair<string, BenchmarkJson>(key, value);
    /// <summary>コンマ区切りのメンバーを読み、メンバーがない場合は空の列を返す。</summary>
    static readonly Sprache.Parser<IEnumerable<KeyValuePair<string, BenchmarkJson>>> Members =
        Member.DelimitedBy(Sprache.Parse.Char(',').Token())
            .Optional().Select(xs => xs.IsDefined ? xs.Get() : []);
    /// <summary>波括弧内のメンバーを名前で引ける辞書にまとめ、オブジェクトノードを返す。</summary>
    static readonly Sprache.Parser<BenchmarkJson> JsonObject =
        Members
            .Contained(Sprache.Parse.Char('{').Token(), Sprache.Parse.Char('}').Token())
            .Select(xs => (BenchmarkJson)new BenchmarkJsonObject(new Dictionary<string, BenchmarkJson>(xs)));
    /// <summary>ルートに値を一つ読み、未消費の文字が残る入力を失敗とする。</summary>
    static readonly Sprache.Parser<BenchmarkJson> Document = WhiteSpaces.Then(_ => Value).End();

    /// <summary>Spracheの比較用文法で入力を末尾まで解析する。</summary>
    /// <param name="input">測定用JSONの全文。</param>
    /// <returns>入力に対応する比較用の値ツリー。</returns>
    public static BenchmarkJson Parse(string input)
        => Document.Parse(input);
}
