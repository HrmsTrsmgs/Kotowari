using SpracheJson;
using Superpower;
using Superpower.Model;
using Character = Superpower.Parsers.Character;
using Span = Superpower.Parsers.Span;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>固定版SpracheJsonの文法と値モデルを使い、巨大JSONをSuperpowerで解析する。</summary>
internal static class SuperpowerJson
{
    /// <summary>構造記号の前後で連続した空白を読み飛ばす。</summary>
    static readonly TextParser<Unit> WhiteSpace = Character.WhiteSpace.IgnoreMany();

    /// <summary>上流のTokenと同じく、構造記号だけを空白で囲む。</summary>
    static TextParser<char> Punctuation(char sign) => Character.EqualTo(sign).Between(WhiteSpace, WhiteSpace);

    /// <summary>コンマがなければ前置空白を戻し、閉じ記号の規則で読み直す。</summary>
    static readonly TextParser<char> Comma = Punctuation(',').Try();

    /// <summary>整数部、小数部、指数部はいずれも数字が0桁なら空文字列を返す。</summary>
    static readonly TextParser<string> Digits = Character.Matching(char.IsDigit, "digit").Many().Text();

    /// <summary>整数部の負号は入力に含まれる場合だけ残す。</summary>
    static readonly TextParser<string> Integer =
        from sign in Span.EqualTo("-").Text().OptionalOrDefault("")
        from digits in Digits
        select sign + digits;

    /// <summary>小数点がなければ小数部全体を省略する。</summary>
    static readonly TextParser<string> Fraction =
        (from dot in Span.EqualTo(".").Text()
         from digits in Digits
         select dot + digits).OptionalOrDefault("");

    /// <summary>指数部は正負どちらの符号も省略できる。</summary>
    static readonly TextParser<string> ExponentSign =
        Span.EqualTo("+").Text().Or(Span.EqualTo("-").Text()).OptionalOrDefault("");

    /// <summary>指数記号がある場合はその綴りと任意の符号、数字列を残す。</summary>
    static readonly TextParser<string> Exponent =
        (from marker in Span.EqualToIgnoreCase("e").Text()
         from sign in ExponentSign
         from digits in Digits
         select marker + sign + digits).OptionalOrDefault("");

    /// <summary>空の数値も含め、数値変換せず入力の綴りを保持する。</summary>
    static readonly TextParser<IJsonValue> Number =
        from integer in Integer
        from fraction in Fraction
        from exponent in Exponent
        select (IJsonValue)new JsonLiteral(integer + fraction + exponent, JsonLiteralType.Number);

    /// <summary>文字列とキーを囲む引用符。開始直後の空白も文字列の一部になる。</summary>
    static readonly TextParser<char> Quote = Character.EqualTo('"');

    /// <summary>エスケープの開始を示すバックスラッシュ。</summary>
    static readonly TextParser<char> Backslash = Character.EqualTo('\\');

    /// <summary>バックスラッシュに続く7種類の符号を上流と同じ順序で試して復号する。</summary>
    static readonly TextParser<char> ControlChar =
        Backslash.IgnoreThen(
            Quote.Or(Backslash)
                .Or(Character.EqualTo('b').Value('\b'))
                .Or(Character.EqualTo('f').Value('\f'))
                .Or(Character.EqualTo('n').Value('\n'))
                .Or(Character.EqualTo('r').Value('\r'))
                .Or(Character.EqualTo('t').Value('\t')));

    /// <summary>引用符とバックスラッシュを除く通常文字を先に試し、次にエスケープを試す。</summary>
    static readonly TextParser<char> StringChar =
        Character.ExceptIn('"', '\\').Or(ControlChar);

    /// <summary>文字列値には空文字列を許す。</summary>
    static readonly TextParser<IJsonValue> StringLiteral =
        StringChar.Many().Text().Between(Quote, Quote)
            .Select(it => (IJsonValue)new JsonLiteral(it, JsonLiteralType.String));

    /// <summary>真偽値を大文字小文字の区別なく読み、元の綴りを残す。</summary>
    static readonly TextParser<IJsonValue> BooleanLiteral =
        Span.EqualToIgnoreCase("true").Or(Span.EqualToIgnoreCase("false")).Text()
            .Select(it => (IJsonValue)new JsonLiteral(it, JsonLiteralType.Boolean));

    /// <summary>nullは文字列を持たない専用のリテラルとして返す。</summary>
    static readonly TextParser<IJsonValue> NullLiteral =
        Span.EqualToIgnoreCase("null").Select(_ => (IJsonValue)new JsonLiteral(null, JsonLiteralType.Null));

    /// <summary>上流のXOrと同じく、入力を消費しない成功では次の候補を試し、失敗なら元の成功を残す。</summary>
    static TextParser<IJsonValue> PreferConsuming(TextParser<IJsonValue> first, TextParser<IJsonValue> next) =>
        input =>
        {
            var result = first(input);
            if (!result.HasValue || result.Remainder.Length != input.Length)
                return result;

            var alternative = next(input);
            return alternative.HasValue ? alternative : result;
        };

    /// <summary>文字列、数値、真偽値、nullの順で試し、空の数値は後続候補が失敗した場合に採用する。</summary>
    static readonly TextParser<IJsonValue> Literal =
        PreferConsuming(PreferConsuming(StringLiteral.Or(Number), BooleanLiteral), NullLiteral);

    /// <summary>オブジェクトと配列は再帰するため、解析時まで参照を遅らせる。</summary>
    static readonly TextParser<IJsonValue> Value =
        Superpower.Parse.Ref(() => ObjectValue ?? throw new InvalidOperationException()).Try()
            .Or(Superpower.Parse.Ref(() => ArrayValue ?? throw new InvalidOperationException()).Try())
            .Or(Literal);

    /// <summary>空配列でも先頭の値を試し、0桁の数値を1要素として読む。</summary>
    static readonly TextParser<IJsonValue> ArrayValue =
        Value.ManyDelimitedBy(Comma)
            .Between(Punctuation('['), Punctuation(']'))
            .Select(elements => (IJsonValue)new JsonArray(elements));

    /// <summary>キーには引用符の内側に1文字以上を要求する。</summary>
    static readonly TextParser<string> Key = StringChar.AtLeastOnce().Text().Between(Quote, Quote);

    /// <summary>コロンの前後の空白を消費してから値を読む。</summary>
    static readonly TextParser<IJsonValue> MemberValue = Punctuation(':').IgnoreThen(Value);

    /// <summary>キーとその値をオブジェクトのメンバーとして返す。</summary>
    static readonly TextParser<KeyValuePair<string, IJsonValue>> Pair =
        from key in Key
        from value in MemberValue
        select new KeyValuePair<string, IJsonValue>(key, value);

    /// <summary>空のオブジェクトを許し、メンバーの格納は上流のコンストラクターに任せる。</summary>
    static readonly TextParser<IJsonValue> ObjectValue =
        Pair.ManyDelimitedBy(Comma)
            .Between(Punctuation('{'), Punctuation('}'))
            .Select(pairs => (IJsonValue)new JsonObject(pairs));

    /// <summary>検証時だけ、計時と同じルートの後に未消費の入力がないことを要求する。</summary>
    static readonly TextParser<IJsonValue> Document = ObjectValue.AtEnd();

    /// <summary>上流と同様に先頭のオブジェクトを解析し、後続の入力は検査しない。</summary>
    /// <param name="input">測定用JSONの全文。</param>
    /// <returns>上流の値モデルで組み立てたルートオブジェクト。</returns>
    /// <exception cref="Superpower.ParseException">先頭のオブジェクトを解析できなかった。</exception>
    /// <exception cref="ArgumentException">同じオブジェクトに重複キーがある。</exception>
    public static JsonObject Parse(string input) => (JsonObject)ObjectValue.Parse(input);

    /// <summary>計時前にルートの解析と入力の全文消費を確認する。</summary>
    internal static JsonObject ParseComplete(string input) => (JsonObject)Document.Parse(input);
}
