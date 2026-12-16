//The MIT License

//Copyright (c) 2014 Ian Wold

//Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

//The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

//THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

namespace Marimo.Kotowari.Benchmarks.JsonParser;

/// <summary>名前付きのJSON値を辞書として保持するオブジェクト。</summary>
public class JsonObject : IJsonValue
{
    /// <summary>キー検索と位置による列挙に使う辞書。差し替えた辞書の比較規則を用いる。</summary>
    public Dictionary<string, IJsonValue> Pairs { get; set; }

    /// <summary>メンバーを持たないオブジェクトを作る。</summary>
    public JsonObject() => Pairs = [];

    /// <summary>キーと値を順に新しい辞書へ追加する。</summary>
    /// <param name="pairs">オブジェクトに含める組。</param>
    /// <exception cref="ArgumentException">キーが重複している。</exception>
    public JsonObject(IEnumerable<KeyValuePair<string, IJsonValue>> pairs)
    {
        Pairs = [];
        if (pairs is not null) foreach (var p in pairs) Pairs.Add(p.Key, p.Value);
    }

    /// <summary>既存のキーに対応する値を読み書きする。代入ではキーを追加しない。</summary>
    /// <param name="key">辞書の比較規則で検索するキー。</param>
    /// <exception cref="ArgumentException">キーが見つからない。</exception>
    public IJsonValue this[string key]
    {
        get
        {
            // Keep the upstream lookup sequence: Pairs can use a caller-supplied comparer.
            if (Pairs.ContainsKey(key)) return Pairs[key];
            else throw new ArgumentException($"Key not found: {key}");
        }
        set
        {
            if (Pairs.ContainsKey(key)) Pairs[key] = value;
            else throw new ArgumentException($"Key not found: {key}");
        }
    }

    /// <summary>辞書の列挙順で既存の値を取得または置換する。</summary>
    /// <param name="i">0から始まる位置。</param>
    /// <exception cref="IndexOutOfRangeException">読み取り位置が範囲外。</exception>
    /// <exception cref="ArgumentOutOfRangeException">置換対象のキーを列挙位置から取得できない。</exception>
    public IJsonValue this[int i]
    {
        get => i >= 0 && i < Pairs.Count
            ? Pairs.ElementAt(i).Value
            : throw new IndexOutOfRangeException($"{i} is outside the bounds of the JsonObject.");
        set => Pairs[Pairs.ElementAt(i).Key] = i >= 0 && i < Pairs.Count
            ? value
            : throw new IndexOutOfRangeException($"{i} is outside the bounds of the JsonObject.");
    }

    /// <summary>メンバーを列挙順に並べ、タブと改行を使ったオブジェクト表現を返す。</summary>
    /// <exception cref="ArgumentOutOfRangeException">メンバーがなく、末尾の区切りを取り除けない。</exception>
    public string ToJson() =>
        $"{{\r\n{string.Concat(from pair in Pairs select $"\"{pair.Key}\": {pair.Value.ToJson()},\r\n")[..^3].Tabify()}\r\n}}";
}
