using Marimo.Kotowari;
using Marimo.Kotowari.Core;
using SpracheJson;
using System.Diagnostics.CodeAnalysis;
#if LEGACY_JSON_SAMPLE
using JsonStringCharacterParser = Marimo.Parser.JsonStringCharacterParser;
#else
using JsonStringCharacterParser = Marimo.Kotowari.Benchmarks.JsonParser.JsonStringCharacterParser;
#endif

namespace Marimo.Kotowari.Benchmarks;

/// <summary>固定版のSpracheJsonと同じ順で規則を組み合わせ、同じ型の木を生成する比較用文法。</summary>
internal static class KotowariJson
{
    /// <summary>上流のTokenと同じく構造記号の前後だけで空白を読み飛ばす。</summary>
    static Parser<char> Token(char sign)
        => new WithWhiteSpaceParser<char>(WhiteSpace, new CharParser(sign).WithWhiteSpace(WhiteSpace));

    /// <summary>前置・後置ともKotowariの空白走査を使う。</summary>
    static readonly Parser<char> WhiteSpace = new ConditionalCharParser(char.IsWhiteSpace);

    /// <summary>オブジェクトのメンバーと配列の要素の区切り。</summary>
    static readonly Parser<char> Comma = Token(',');

    /// <summary>各数値成分に共通の、0桁以上の数字列。</summary>
    static readonly Parser<string> Digits =
        ParserConverter.Create(new ZeroOrMoreParser<char>(new ConditionalCharParser(char.IsDigit)), Text);

    /// <summary>整数部の負号を元の位置に残す。</summary>
    static readonly Parser<string> Integer =
        ParserConverter.Create(
            SequenceParser.Create(OptionalParser.Create(new CharParser('-')), Digits),
            it => (it.Item1.IsPresent ? "-" : "") + it.Item2);

    /// <summary>小数点と後続の数字列。</summary>
    static readonly Parser<string> Fraction =
        ParserConverter.Create(SequenceParser.Create(new CharParser('.'), Digits), it => it.Item1 + it.Item2);

    /// <summary>指数記号の綴りと任意の符号を保つ。</summary>
    static readonly Parser<string> Exponent =
        ParserConverter.Create(
            SequenceParser.Create(
                new CharParser('e', ignoreCase: true),
                OptionalParser.Create(new OrParser<char>(new CharParser('+'), new CharParser('-'))),
                Digits),
            it => it.Item1 + (it.Item2.IsPresent ? it.Item2.Value.ToString() : "") + it.Item3);

    /// <summary>整数部に任意の小数部、指数部を続ける。空の数値も成功になる。</summary>
    static readonly Parser<IJsonValue> Number =
        new ParserConverter<(string, Optional<string>, Optional<string>), IJsonValue>(
            SequenceParser.Create(Integer, OptionalParser.Create(Fraction), OptionalParser.Create(Exponent)),
            it => new JsonLiteral(it.Item1 + it.Item2.Value + it.Item3.Value, JsonLiteralType.Number));

    /// <summary>引用符とバックスラッシュ以外はそのまま残し、対応するエスケープを復号する。</summary>
    static readonly Parser<char> StringCharacter =
        new JsonStringCharacterParser(
            new OrParser<char>(
                new ConditionalCharParser(it => it is not ('"' or '\\')),
                ParserConverter.Create(
                    SequenceParser.Create(
                        new CharParser('\\'),
                        new OrParser<char>(
                            new CharParser('"'), new CharParser('\\'),
                            Escaped('b', '\b'), Escaped('f', '\f'), Escaped('n', '\n'),
                            Escaped('r', '\r'), Escaped('t', '\t'))),
                    it => it.Item2)));

    /// <summary>エスケープ開始記号の後で符号に対応する制御文字を返す。</summary>
    static Parser<char> Escaped(char sign, char value) => ParserConverter.Create(new CharParser(sign), _ => value);

    /// <summary>キーと値の引用符の内側だけを文字列化する。</summary>
    static Parser<string> Quoted(Parser<IEnumerable<char>> content)
        => ParserConverter.Create(SequenceParser.Create(new CharParser('"'), content, new CharParser('"')), it => Text(it.Item2));

    /// <summary>読み取った文字を入力順に連結する。</summary>
    static string Text(IEnumerable<char> characters) => new([.. characters]);

    /// <summary>数値が入力を消費しなかったときだけ真偽値、nullの順に試す。</summary>
    static readonly Parser<IJsonValue> Literal =
        new OrParser<IJsonValue>(
            new ParserConverter<string, IJsonValue>(
                Quoted(new ZeroOrMoreParser<char>(StringCharacter)),
                text => new JsonLiteral(text, JsonLiteralType.String)),
            new PreferConsumingLiteral(
                Number,
                new OrParser<IJsonValue>(
                    new ParserConverter<string, IJsonValue>(
                        new OrParser<string>(new WordParser("true", true), new WordParser("false", true)),
                        word => new JsonLiteral(word, JsonLiteralType.Boolean)),
                    new ParserConverter<string, IJsonValue>(
                        new WordParser("null", true),
                        _ => new JsonLiteral(null, JsonLiteralType.Null)))));

    /// <summary>上流のXOrに従い、残りの候補も失敗した場合は空の数値を採用する。</summary>
    sealed class PreferConsumingLiteral(Parser<IJsonValue> number, Parser<IJsonValue> alternatives) : Parser<IJsonValue>
    {
        /// <inheritdoc/>
        protected override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out IJsonValue parsed)
        {
            if (!TryParseChild(number, start, out next, out parsed))
                return TryParseChild(alternatives, start, out next, out parsed);

            if (next.Index == start.Index && TryParseChild(alternatives, start, out var end, out var value))
            {
                next = end;
                parsed = value;
            }
            return true;
        }
    }

    /// <summary>上流のRefと同じく、オブジェクト、配列を遅延参照し、最後にリテラルを試す。</summary>
    static readonly Parser<IJsonValue> Value =
        new OrParser<IJsonValue>(
            new RecursiveParser<IJsonValue>(() => ObjectValue ?? throw new InvalidOperationException()),
            new RecursiveParser<IJsonValue>(() => ArrayValue ?? throw new InvalidOperationException()),
            Literal);

    /// <summary>区切られた値を上流の配列コンストラクターに渡す。</summary>
    static readonly Parser<IJsonValue> ArrayValue =
        new ParserConverter<(char, IEnumerable<IJsonValue>, char), IJsonValue>(
            SequenceParser.Create(Token('['), new DelimitedSequenceParser<IJsonValue, char>(Value, Comma), Token(']')),
            it => new JsonArray(it.Item2));

    /// <summary>キーは1文字以上。コロンに続く値と組にする。</summary>
    static readonly Parser<KeyValuePair<string, IJsonValue>> Member =
        ParserConverter.Create(
            SequenceParser.Create(Quoted(new OneOrMoreParser<char>(StringCharacter)), Token(':'), Value),
            it => new KeyValuePair<string, IJsonValue>(it.Item1, it.Item3));

    /// <summary>空の列を許す区切り解析の結果を、上流のオブジェクトに渡す。</summary>
    static readonly Parser<IJsonValue> ObjectValue =
        new ParserConverter<(char, IEnumerable<KeyValuePair<string, IJsonValue>>, char), IJsonValue>(
            SequenceParser.Create(
                Token('{'),
                new DelimitedSequenceParser<KeyValuePair<string, IJsonValue>, char>(Member, Comma),
                Token('}')),
            it => new JsonObject(it.Item2));

    /// <summary>上流と同じく、計時時はルートの成功を要求する。</summary>
    internal static JsonObject Parse(string input) => (JsonObject)ObjectValue.Parse(new Cursol(input)).Parsed;

    /// <summary>計時前に同じルートの消費位置を検査する。</summary>
    internal static JsonObject ParseComplete(string input)
    {
        var result = ObjectValue.Parse(new Cursol(input));
        if (!result.IsSuccess || result.Cursol.Index != input.Length)
            throw new InvalidDataException("Kotowari did not consume the complete input.");
        return (JsonObject)result.Parsed;
    }
}
