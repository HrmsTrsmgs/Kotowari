using Pidgin;
using SpracheJson;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>固定したSpracheJsonの文法と値モデルを使い、Pidginで比較入力を解析します。</summary>
internal static class PidginJson
{
    /// <summary>上流のTokenと同様、構造記号の前後だけで空白を読み飛ばします。</summary>
    static Parser<char, char> Punctuation(char character) => Pidgin.Parser.Char(character).Between(Pidgin.Parser.SkipWhitespaces);

    /// <summary>コンマがない場合は前置空白も戻し、閉じ記号の規則に読ませます。</summary>
    static readonly Parser<char, char> Comma = Pidgin.Parser.Try(Punctuation(','));

    /// <summary>キーと文字列を囲む引用符です。</summary>
    static readonly Parser<char, char> Quote = Pidgin.Parser.Char('"');

    /// <summary>エスケープの開始を示すバックスラッシュです。</summary>
    static readonly Parser<char, char> Backslash = Pidgin.Parser.Char('\\');

    /// <summary>上流で定義された7種類の符号を復号します。</summary>
    static readonly Parser<char, char> ControlCharacter =
        Backslash.Then(Pidgin.Parser.OneOf('"', '\\', 'b', 'f', 'n', 'r', 't'))
            .Select(
                character => character switch
                {
                    'b' => '\b',
                    'f' => '\f',
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    _ => character
                });

    /// <summary>引用符とバックスラッシュを除く通常文字を先に試し、次にエスケープを試します。</summary>
    static readonly Parser<char, char> StringCharacter =
        Pidgin.Parser.AnyCharExcept('"', '\\').Or(ControlCharacter);

    /// <summary>キーには少なくとも1文字が必要です。</summary>
    static readonly Parser<char, string> Key = StringCharacter.AtLeastOnceString().Between(Quote);

    /// <summary>値の引用符内には空文字列も許します。</summary>
    static readonly Parser<char, JsonLiteral> StringValue =
        StringCharacter.ManyString().Between(Quote).Select(text => new JsonLiteral(text, JsonLiteralType.String));

    /// <summary>真偽値を大文字小文字の区別なく読み、入力の綴りを保持します。</summary>
    static readonly Parser<char, JsonLiteral> Boolean =
        Pidgin.Parser.CIString("true").Or(Pidgin.Parser.CIString("false"))
            .Select(word => new JsonLiteral(word, JsonLiteralType.Boolean));

    /// <summary>nullは出現ごとに値文字列を持たないノードを作ります。</summary>
    static readonly Parser<char, JsonLiteral> Null =
        Pidgin.Parser.CIString("null").Select(_ => new JsonLiteral(null, JsonLiteralType.Null));

    /// <summary>整数部・小数部・指数部のいずれも0桁以上の数字を受け入れます。</summary>
    static readonly Parser<char, string> Digits = Pidgin.Parser<char>.Token(char.IsDigit).ManyString();

    /// <summary>任意の負号と整数部の数字列を合わせます。</summary>
    static readonly Parser<char, string> Integer =
        Pidgin.Parser.Char('-').Optional().Then(Digits, (minus, digits) => $"{(minus.HasValue ? "-" : "")}{digits}");

    /// <summary>小数点と数字列を元の綴りのまま保持します。</summary>
    static readonly Parser<char, string> Fraction =
        Pidgin.Parser.Char('.').Then(Digits, (dot, digits) => $"{dot}{digits}");

    /// <summary>指数記号の大文字小文字と任意の符号を保持します。</summary>
    static readonly Parser<char, string> Exponent =
        Pidgin.Parser.Map(
            (marker, sign, digits) => $"{marker}{(sign.HasValue ? sign.Value.ToString() : "")}{digits}",
            Pidgin.Parser.CIChar('e'),
            Pidgin.Parser.Char('+').Or(Pidgin.Parser.Char('-')).Optional(),
            Digits);

    /// <summary>整数部と任意の小数部・指数部をつなぎ、空の綴りでも数値ノードを作ります。</summary>
    static readonly Parser<char, JsonLiteral> Number =
        Pidgin.Parser.Map(
            (integer, fraction, exponent) =>
                new JsonLiteral(
                    $"{integer}{fraction.GetValueOrDefault("")}{exponent.GetValueOrDefault("")}",
                    JsonLiteralType.Number),
            Integer,
            Fraction.Optional(),
            Exponent.Optional());

    /// <summary>空数値の位置で真偽値、nullの順に試し、両方が失敗したら開始位置に戻します。</summary>
    static readonly Parser<char, Maybe<JsonLiteral>> AfterEmptyNumber =
        Pidgin.Parser.Try(Boolean).Or(Pidgin.Parser.Try(Null)).Optional();

    /// <summary>数値が入力を消費した場合は、次の候補を試しません。</summary>
    static readonly Parser<char, Maybe<JsonLiteral>> KeepNumber = Pidgin.Parser<char>.Return(default(Maybe<JsonLiteral>));

    /// <summary>上流のXOrに合わせ、無消費で成功した空数値は後続候補がすべて失敗したときに採用します。</summary>
    static readonly Parser<char, JsonLiteral> Literal =
        StringValue.Or(
            Number.Then(
                number => number.Value == "" ? AfterEmptyNumber : KeepNumber,
                (number, alternative) => alternative.GetValueOrDefault(number)));

    /// <summary>オブジェクトと配列を順に試し、失敗時は開始位置に戻って次の候補を読みます。</summary>
    static readonly Parser<char, IJsonValue> Value =
        Pidgin.Parser.OneOf(
            Pidgin.Parser.Try(Pidgin.Parser.Rec(() => ObjectValue ?? throw new InvalidOperationException()))
                .Select<IJsonValue>(it => it),
            Pidgin.Parser.Try(Pidgin.Parser.Rec(() => ArrayValue ?? throw new InvalidOperationException()))
                .Select<IJsonValue>(it => it),
            Literal.Select<IJsonValue>(it => it));

    /// <summary>空の角括弧でも先頭の値が空の数値として成功し、1要素の配列になります。</summary>
    static readonly Parser<char, JsonArray> ArrayValue =
        Value.SeparatedAtLeastOnce(Comma).Optional()
            .Between(Punctuation('['), Punctuation(']'))
            .Select(elements => new JsonArray(elements.GetValueOrDefault()));

    /// <summary>キーとコロンに続く値を組にします。</summary>
    static readonly Parser<char, KeyValuePair<string, IJsonValue>> Member =
        Key.Before(Punctuation(':')).Then(Value, (key, value) => new KeyValuePair<string, IJsonValue>(key, value));

    /// <summary>コンマで区切られたメンバー列を上流のオブジェクトに渡します。</summary>
    static readonly Parser<char, JsonObject> ObjectValue =
        Member.SeparatedAtLeastOnce(Comma).Optional()
            .Between(Punctuation('{'), Punctuation('}'))
            .Select(pairs => new JsonObject(pairs.GetValueOrDefault()));

    /// <summary>検証時だけ、計時するルートの直後に入力終端を要求します。</summary>
    static readonly Parser<char, JsonObject> Document = ObjectValue.Before(Pidgin.Parser<char>.End);

    /// <summary>上流と同じく、先頭のオブジェクトを解析します。</summary>
    /// <param name="input">測定入力。</param>
    /// <returns>上流の値モデルで構築したオブジェクト。</returns>
    /// <exception cref="Pidgin.ParseException">先頭のオブジェクトを解析できない場合。</exception>
    /// <exception cref="ArgumentException">同じオブジェクトに重複するキーがある場合。</exception>
    public static JsonObject Parse(string input) => ObjectValue.ParseOrThrow(input);

    /// <summary>計時外の検証で、解析結果と併せて全文消費を確認します。</summary>
    internal static JsonObject ParseComplete(string input) => Document.ParseOrThrow(input);
}
