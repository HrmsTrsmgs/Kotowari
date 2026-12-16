// The MIT License
// Copyright (c) 2014 Ian Wold
// Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
// The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

using System.Collections;
using System.Text;

namespace Marimo.Kotowari.Benchmarks.JsonParser;

/// <summary>固定した参照元と同じ型選択と書式でCLR値をJSON文字列にする。</summary>
static class JsonSerializer
{
    /// <summary>宣言型の公開プロパティ、次にフィールドを列挙し、名前と値の組を出力する。</summary>
    static string SerializeObject(Type type, object toWrite)
    {
        var builder = new StringBuilder();
        if (type.IsClass)
        {
            foreach (var property in type.GetProperties())
            {
                builder.Append($"\"{property.Name}\": {SerializeValue(property.PropertyType, property.GetValue(toWrite))},\r\n");
            }

            foreach (var field in type.GetFields())
            {
                builder.Append($"\"{field.Name}\": {SerializeValue(field.FieldType, field.GetValue(toWrite))},\r\n");
            }
        }

        return $"{{\r\n{builder.ToString()[..^3].Tabify()}\r\n}}";
    }

    /// <summary>要素を列挙順に実行時の型で書き出す。空の配列とnull要素には対応しない。</summary>
    static string SerializeArray(object toWrite)
    {
        var builder = new StringBuilder();
        foreach (var element in (IList)toWrite)
        {
            builder.Append($"{SerializeValue(element.GetType(), element)},\r\n");
        }

        return $"[\r\n{builder.ToString()[..^3].Tabify()}\r\n]";
    }

    /// <summary>double・bool・stringをリテラルとして出力し、他の型は拒否する。</summary>
    static string SerializeLiteral(Type type, object toWrite)
    {
        if (type.IsEquivalentTo(typeof(double))) return Convert.ToDouble(toWrite).ToString();
        if (type.IsEquivalentTo(typeof(bool))) return toWrite is true ? "true" : "false";
        if (type.IsEquivalentTo(typeof(string))) return $"\"{((string)toWrite).ToJsonString()}\"";

        throw new ArgumentException($"{type} can't be serialized as a literal JSON value.");
    }

    /// <summary>nullを先に処理し、配列・リテラル・オブジェクトの出力規則を宣言型から選ぶ。</summary>
    internal static string SerializeValue(Type type, object? toWrite) =>
        toWrite is null
            ? "null"
        : type.GetInterface("System.Collections.IList") is not null || type.IsArray
            ? SerializeArray(toWrite)
        : type.IsPrimitive || type.IsEquivalentTo(typeof(string)) || type.IsEquivalentTo(typeof(bool))
            ? SerializeLiteral(type, toWrite)
        : SerializeObject(type, toWrite);
}
