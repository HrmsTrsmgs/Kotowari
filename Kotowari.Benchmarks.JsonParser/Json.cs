using Marimo.Kotowari;
using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Benchmarks.JsonParser;

/// <summary>SpracheJsonの比較用文法でオブジェクトを解析し、JSON値とCLR値を相互に変換する。</summary>
public class Json
{
    /// <summary>JSON値を指定したCLR型に対応付ける。数値は整数型へ暗黙変換しない。</summary>
    /// <typeparam name="T">変換先の型。</typeparam>
    /// <param name="toMap">変換するJSON値。</param>
    /// <returns>指定した型の非null値。</returns>
    /// <exception cref="ArgumentException">変換結果がnull、または指定した型として返せない。</exception>
    public static T Map<T>(IJsonValue toMap) =>
        JsonMapper.MapValue(typeof(T), toMap) is T mapped
            ? mapped
            : throw new ArgumentException($"Cannot map value to type {typeof(T)}.", nameof(toMap));

    /// <summary>入力先頭のオブジェクトを解析し、指定した型の公開メンバーに値を割り当てる。</summary>
    /// <typeparam name="T">変換先の型。</typeparam>
    /// <param name="toMap">JSONオブジェクトで始まる文字列。</param>
    /// <returns>解析結果を変換した値。</returns>
    /// <exception cref="ParseException">先頭のオブジェクトを解析できない。</exception>
    public static T Deserialize<T>(string toMap) => Map<T>(Parse(toMap));

    /// <summary>参照元サンプルの規則に従ってCLR値またはJSON値を文字列にする。</summary>
    /// <typeparam name="T">CLR値のメンバーを選ぶ際に使う宣言型。</typeparam>
    /// <param name="toWrite">出力する値。nullはJSONのnullとして出力する。</param>
    /// <returns>JSON形式の文字列。</returns>
    /// <exception cref="ArgumentException">整数型など未対応のプリミティブ型を指定した。</exception>
    public static string Serialize<T>(T toWrite) =>
        toWrite is IJsonValue value ? value.ToJson() : JsonSerializer.SerializeValue(typeof(T), toWrite);

    /// <summary>字句境界で参照元と同じUnicode空白を1文字読む。</summary>
    static readonly Parser<char> WhiteSpace =
        new ConditionalCharParser(char.IsWhiteSpace);

    /// <summary>文字列やキーを区切る引用符。直後の空白を文字列の一部として残す。</summary>
    static readonly Parser<char> DoubleQuote = new CharParser('"');

    /// <summary>数値の整数部と小数部の境界を読む。</summary>
    static readonly Parser<char> Dot = new CharParser('.');

    /// <summary>指数部の正の符号を読む。</summary>
    static readonly Parser<char> Plus = new CharParser('+');

    /// <summary>指数部の負の符号を読む。</summary>
    static readonly Parser<char> Minus = new CharParser('-');

    /// <summary>エスケープ列の先頭を読む。</summary>
    static readonly Parser<char> BackSlash = new CharParser('\\');

    /// <summary>構造記号を読んだときだけ後続の空白を消費するパーサーを作る。</summary>
    static Parser<char> Punctuation(char character) => new CharParser(character).WithWhiteSpace(WhiteSpace);

    /// <summary>オブジェクトの開始を読み、キーまたは閉じ記号の直前まで空白を消費する。</summary>
    static readonly Parser<char> BraceOpenSign = Punctuation('{');
    /// <summary>オブジェクトの終わりとそれに続く空白を読む。</summary>
    static readonly Parser<char> BraceCloseSign = Punctuation('}');
    /// <summary>配列の開始と最初の要素までの空白を読む。</summary>
    static readonly Parser<char> BracketOpenSign = Punctuation('[');
    /// <summary>配列の終わりとそれに続く空白を読む。</summary>
    static readonly Parser<char> BracketCloseSign = Punctuation(']');
    /// <summary>キーと値の区切りを読み、値の前の空白を消費する。</summary>
    static readonly Parser<char> ColonSign = Punctuation(':');
    /// <summary>要素またはメンバーの区切りを読み、次の字句の前の空白を消費する。</summary>
    static readonly Parser<char> CommaSign = Punctuation(',');

    /// <summary>大文字小文字を区別せずnullを読み、値の文字列を持たないリテラルを返す。</summary>
    static readonly Parser<JsonLiteral> JNull =
        new ParserConverter<string, JsonLiteral>(
            new WordParser("null", true).WithWhiteSpace(WhiteSpace),
            _ => new JsonLiteral(LiteralType.Null));

    /// <summary>真偽値を大文字小文字を区別せず読み、入力の綴りはそのまま保持する。</summary>
    static readonly Parser<JsonLiteral> JBoolean =
        new ParserConverter<string, JsonLiteral>(
            new OrParser<string>(
                new WordParser("true", true),
                new WordParser("false", true)).WithWhiteSpace(WhiteSpace),
            word => new JsonLiteral(word, LiteralType.Boolean));

    /// <summary>参照元の数値文法に合わせ、ASCIIに限らずUnicodeの十進数字を1文字読む。</summary>
    static readonly Parser<char> Digit =
        new ConditionalCharParser(char.IsDigit);

    /// <summary>連続する数字を文字列にする。参照元と同様、数字がなくても空文字列で成功する。</summary>
    static readonly Parser<string> Digits =
        new ParserConverter<IEnumerable<char>, string>(
            new ZeroOrMoreParser<char>(Digit),
            chars => new string([.. chars]));

    /// <summary>指数記号、任意の符号、数字列を元の綴りのまま結合する。</summary>
    static readonly Parser<string> JExp =
        new ParserConverter<(char, Optional<char>, string), string>(
            new SequenceParser<char, Optional<char>, string>(
                new CharParser('e', true),
                new OptionalParser<char>(
                    new OrParser<char>(Plus, Minus)),
                Digits),
            tuple => tuple.Item1.ToString()
            + (tuple.Item2.IsPresent ? tuple.Item2.Value.ToString() : "")
            + tuple.Item3);

    /// <summary>小数点とそれに続く0文字以上の数字を読む。</summary>
    static readonly Parser<string> JFrac =
        new ParserConverter<(char, string), string>(
            new SequenceParser<char, string>(Dot, Digits),
            tuple => $"{tuple.Item1}{tuple.Item2}");

    /// <summary>任意の負号に続く数字列を読む。整数部は空でもよい。</summary>
    static readonly Parser<string> JInt =
        new ParserConverter<(Optional<char>, string), string>(
            new SequenceParser<Optional<char>, string>(
                new OptionalParser<char>(new CharParser('-')),
                Digits),
            tuple => $"{(tuple.Item1.IsPresent ? "-" : "")}{tuple.Item2}");

    /// <summary>整数部に任意の小数部・指数部をつなぎ、数値変換せずリテラルとして保持します。数値全体の成功後に空白を読み飛ばします。</summary>
    static readonly Parser<JsonLiteral> JNumber =
        new ParserConverter<(string, Optional<string>, Optional<string>), JsonLiteral>(
            new SequenceParser<string, Optional<string>, Optional<string>>(
                JInt,
                new OptionalParser<string>(JFrac),
                new OptionalParser<string>(JExp)),
            tuple =>
                new JsonLiteral(
                    tuple.Item1
                    + (tuple.Item2.IsPresent ? tuple.Item2.Value : "")
                    + (tuple.Item3.IsPresent ? tuple.Item3.Value : ""),
                    LiteralType.Number)).Raw().WithWhiteSpace(WhiteSpace);

    /// <summary>バックスラッシュに続く符号1文字を対応する復号後の文字に変換する。</summary>
    static Parser<char> Escaped(char encoded, char decoded)
        => ParserConverter.Create(new CharParser(encoded), _ => decoded);

    /// <summary>引用符、バックスラッシュ、および対応する制御文字のエスケープを復号する。</summary>
    static readonly Parser<char> ControlChar =
        new ParserConverter<(char, char), char>(
            new SequenceParser<char, char>(
                BackSlash,
                new OrParser<char>(
                    Escaped('"', '"'),
                    Escaped('\\', '\\'),
                    Escaped('b', '\b'),
                    Escaped('n', '\n'),
                    Escaped('f', '\f'),
                    Escaped('r', '\r'),
                    Escaped('t', '\t'))),
            tuple => tuple.Item2);

    // 固定2文字の除外をまとめ、通常文字ごとの候補走査と文字の再取得を省く。
    /// <summary>文字列中の通常文字またはエスケープを1文字分読む。入力終端では成功しない。</summary>
    static readonly Parser<char> JChar =
        new JsonStringCharacterParser(
            new OrParser<char>(
                new ConditionalCharParser(it => it is not ('"' or '\\')),
                ControlChar));

    /// <summary>引用符内の0文字以上を復号し、内側の空白を値に残します。閉じ引用符の後ろで空白を読み飛ばします。</summary>
    static readonly Parser<JsonLiteral> JString =
        new ParserConverter<(char, IEnumerable<char>, char), JsonLiteral>(
            new SequenceParser<char, IEnumerable<char>, char>(
                DoubleQuote,
                new ZeroOrMoreParser<char>(JChar),
                DoubleQuote),
            tuple => new JsonLiteral(new string([.. tuple.Item2]), LiteralType.String)).Raw().WithWhiteSpace(WhiteSpace);

    /// <summary>文字列・真偽値・nullを先に試し、最後に空文字列も受理する数値規則を試す。</summary>
    static readonly Parser<JsonLiteral> JLiteral =
        new OrParser<JsonLiteral>(
            JString,
            JBoolean,
            JNull,
            JNumber);

    /// <summary>配列・オブジェクト・リテラルのいずれかを読む。再帰する規則の参照を初期化後まで遅らせる。</summary>
    static readonly Parser<IJsonValue> JValue =
        new OrParser<IJsonValue>(
            new RecursiveParser<IJsonValue>(
                () => new ParserConverter<JsonArray, IJsonValue>(
                    JArray ?? throw new InvalidOperationException(),
                    array => array)),
            new RecursiveParser<IJsonValue>(
                () => new ParserConverter<JsonObject, IJsonValue>(
                    JObject ?? throw new InvalidOperationException(),
                    obj => obj)),
            new ParserConverter<JsonLiteral, IJsonValue>(JLiteral, literal => literal));

    /// <summary>配列要素をカンマで区切って読み、入力順に返す。</summary>
    static readonly Parser<IEnumerable<IJsonValue>> JElements =
        new DelimitedSequenceParser<IJsonValue, char>(
            JValue,
            CommaSign);

    /// <summary>角括弧内の要素列を配列にする。空表記でも空の数値が1要素になる。</summary>
    static readonly Parser<JsonArray> JArray =
        new ParserConverter<(char, IEnumerable<IJsonValue>, char), JsonArray>(
            new SequenceParser<char, IEnumerable<IJsonValue>, char>(
                BracketOpenSign,
                JElements,
                BracketCloseSign),
            tuple => new JsonArray(tuple.Item2));


    /// <summary>引用符内の1文字以上をキーとして読み、空白もキーの一部にします。空のキーは受理しません。</summary>
    static readonly Parser<string> JKey =
        new ParserConverter<(char, IEnumerable<char>, char), string>(
            new SequenceParser<char, IEnumerable<char>, char>(
                DoubleQuote,
                new OneOrMoreParser<char>(JChar),
                DoubleQuote),
            tuple => new string([.. tuple.Item2])).Raw().WithWhiteSpace(WhiteSpace);

    /// <summary>キーとコロンに続く値を組にする。</summary>
    static readonly Parser<KeyValuePair<string, IJsonValue>> JPair =
        new ParserConverter<(string, char, IJsonValue), KeyValuePair<string, IJsonValue>>(
            new SequenceParser<string, char, IJsonValue>(
                JKey,
                ColonSign,
                JValue),
            tuple => new(tuple.Item1, tuple.Item3));

    /// <summary>波括弧内のメンバー列を辞書にする。同じキーが複数あれば辞書化で失敗する。</summary>
    static readonly Parser<JsonObject> JObject =
        new ParserConverter<(char, IEnumerable<KeyValuePair<string, IJsonValue>>, char), JsonObject>(
            new SequenceParser<char, IEnumerable<KeyValuePair<string, IJsonValue>>, char>(
                BraceOpenSign,
                new DelimitedSequenceParser<KeyValuePair<string, IJsonValue>, char>(
                    JPair,
                    CommaSign),
                BraceCloseSign),
            tuple => new JsonObject { Pairs = tuple.Item2.ToDictionary(kv => kv.Key, kv => kv.Value) });

    /// <summary>文書先頭の空白を消費し、ルートをオブジェクトとして読む。</summary>
    static readonly Parser<JsonObject> Document = new WithWhiteSpaceParser<JsonObject>(WhiteSpace, JObject);

    /// <summary>先頭のオブジェクトを解析する。その後に未消費の入力があっても成功する。</summary>
    /// <param name="text">先頭に空白を含んでもよい入力。</param>
    /// <returns>読み取ったオブジェクト。</returns>
    /// <exception cref="ParseException">オブジェクトの解析結果が失敗だった。</exception>
    /// <exception cref="ArgumentException">同一オブジェクトに重複キーがある。</exception>
    public static JsonObject Parse(string text)
    {
        var result = ParseDocument(text);
        return result.IsSuccess ? result.Parsed : throw new ParseException();
    }

    /// <summary>ベンチマークが全文消費を検証できるよう、解析後のカーソルを含む結果を返す。</summary>
    internal static ParseResult<JsonObject> ParseDocument(string text)
        => Document.Parse(new Cursol(text));
}
