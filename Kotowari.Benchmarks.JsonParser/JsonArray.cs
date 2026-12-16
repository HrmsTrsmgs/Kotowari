//The MIT License

//Copyright (c) 2014 Ian Wold

//Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

//The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

//THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

namespace Marimo.Kotowari.Benchmarks.JsonParser;

/// <summary>名前のないJSON値を入力順に保持する配列。</summary>
public class JsonArray : IJsonValue
{
    /// <summary>列挙・添字アクセス・文字列化で共用する要素列。</summary>
    public List<IJsonValue> Elements { get; set; }

    /// <summary>要素を持たない配列を作る。</summary>
    public JsonArray() => Elements = [];

    /// <summary>列挙した値を入力順に新しいリストへ格納する。要素自体は複製しない。</summary>
    /// <param name="elements">配列に含める要素列。</param>
    public JsonArray(IEnumerable<IJsonValue> elements)
    {
        Elements = [];
        if (elements is not null) foreach (var e in elements) Elements.Add(e);
    }

    /// <summary>配列は名前付きキーでの読み書きをサポートしない。</summary>
    /// <param name="key">要求されたキー。</param>
    /// <exception cref="NotImplementedException">読み取り・書き込みのどちらも利用できない。</exception>
    public IJsonValue this[string key]
    {
        get => throw new NotImplementedException("Cannot access JSONArray by string.");
        set => throw new NotImplementedException("Cannot access JSONArray by string.");
    }

    /// <summary>既存の要素を位置で取得または置換する。</summary>
    /// <param name="i">0から始まる要素位置。</param>
    /// <exception cref="IndexOutOfRangeException">位置に対応する要素がない。</exception>
    public IJsonValue this[int i]
    {
        get
        {
            if (0 <= i && i < Elements.Count) return Elements[i];
            else throw new IndexOutOfRangeException($"{i} is out of range.");
        }
        set
        {
            if (0 <= i && i < Elements.Count) Elements[i] = value;
            else throw new IndexOutOfRangeException($"{i} is out of range.");
        }
    }

    /// <summary>要素を入力順に並べ、タブと改行を使った配列表現を返す。</summary>
    /// <exception cref="ArgumentOutOfRangeException">要素がなく、末尾の区切りを取り除けない。</exception>
    public string ToJson() =>
        $"[\r\n{string.Concat(from element in Elements select $"{element.ToJson()},\r\n")[..^3].Tabify()}\r\n]";
}
