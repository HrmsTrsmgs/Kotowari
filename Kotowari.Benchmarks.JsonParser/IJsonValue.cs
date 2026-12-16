//The MIT License

//Copyright (c) 2014 Ian Wold

//Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

//The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

//THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

namespace Marimo.Kotowari.Benchmarks.JsonParser;

/// <summary>解析結果のオブジェクト・配列・リテラルを共通に扱うための値。</summary>
public interface IJsonValue
{
    /// <summary>参照元サンプルの表現規則で値を文字列に戻す。</summary>
    /// <returns>JSON形式の文字列。空のコンテナーなど、表現できない値もある。</returns>
    string ToJson();

    /// <summary>オブジェクトの既存キーに対応する値を取得または置換する。</summary>
    /// <param name="key">メンバー名。</param>
    /// <exception cref="NotImplementedException">配列またはリテラルに対してキーを指定した。</exception>
    IJsonValue this[string key] { get; set; }

    /// <summary>配列の要素またはオブジェクト内の値を列挙順の位置で取得または置換する。</summary>
    /// <param name="i">0から始まる位置。</param>
    /// <exception cref="NotImplementedException">リテラルには位置を指定できない。</exception>
    IJsonValue this[int i] { get; set; }
}
