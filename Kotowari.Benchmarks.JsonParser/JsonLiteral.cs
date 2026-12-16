//The MIT License

//Copyright (c) 2014 Ian Wold

//Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

//The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

//THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

namespace Marimo.Kotowari.Benchmarks.JsonParser;

/// <summary>文字列・数値・真偽値・nullを、文字列表現と種別の組で保持する。</summary>
public class JsonLiteral : IJsonValue
{
    /// <summary>数値・真偽値では元の綴り、文字列では復号済みの内容を保持する。</summary>
    public string? Value { get; set; }

    /// <summary>値の取り出し方とJSON表現を決める種別。</summary>
    public LiteralType ValueType { get; set; }

    /// <summary>文字列表現をnullのままにして種別だけを設定する。</summary>
    /// <param name="type">作成するリテラルの種別。</param>
    public JsonLiteral(LiteralType type)
        => ValueType = type;

    /// <summary>文字列表現と種別を設定する。構築時に数値などの妥当性は検査しない。</summary>
    /// <param name="value">保存する文字列。</param>
    /// <param name="type">取り出すときの解釈。</param>
    public JsonLiteral(string value, LiteralType type)
    {
        Value = value;
        ValueType = type;
    }

    /// <summary>種別に応じてCLR値として取り出す。数値の変換には現在のカルチャーを使う。</summary>
    /// <returns>文字列、double、bool、またはnull。</returns>
    /// <exception cref="FormatException">数値の文字列をdoubleに変換できない。</exception>
    public object? Get() => ValueType switch
    {
        LiteralType.String => Value,
        LiteralType.Number => Convert.ToDouble(Value),
        LiteralType.Boolean => Value?.ToLower() == "true",
        _ => null
    };

    /// <summary>リテラルはキーでの読み書きをサポートしない。</summary>
    /// <param name="key">要求されたキー。</param>
    /// <exception cref="NotImplementedException">リテラルはメンバーを持たない。</exception>
    public IJsonValue this[string key]
    {
        get => throw new NotImplementedException("Cannot access JSONArray by string.");
        set => throw new NotImplementedException("Cannot access JSONArray by string.");
    }

    /// <summary>リテラルは位置での読み書きをサポートしない。</summary>
    /// <param name="i">要求された位置。</param>
    /// <exception cref="NotImplementedException">リテラルは要素列を持たない。</exception>
    public IJsonValue this[int i]
    {
        get => throw new NotImplementedException("Cannot access JSONArray by string.");
        set => throw new NotImplementedException("Cannot access JSONArray by string.");
    }

    /// <summary>保存した文字列をエスケープせずに返す。値がnullなら空文字列を返す。</summary>
    public override string ToString() => Value ?? string.Empty;

    /// <summary>文字列はエスケープして引用符で囲み、nullはキーワードに、他の値は保存した綴りに戻す。</summary>
    public string ToJson() => ValueType switch
    {
        LiteralType.String => $"\"{Value?.ToJsonString()}\"",
        LiteralType.Null => "null",
        _ => Value ?? string.Empty
    };
}
