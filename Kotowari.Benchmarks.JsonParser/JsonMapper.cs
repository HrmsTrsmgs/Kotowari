// The MIT License
// Copyright (c) 2014 Ian Wold
// Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
// The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

namespace Marimo.Kotowari.Benchmarks.JsonParser;

/// <summary>固定した参照元と同じ規則でJSON値をCLR値に対応付ける。</summary>
static class JsonMapper
{
    /// <summary>対象クラスを生成し、JSONのキーと名前が一致する公開プロパティとフィールドだけに値を設定する。</summary>
    static object? MapObject(Type type, JsonObject toMap)
    {
        if (!type.IsClass) return null;

        var mapped = Activator.CreateInstance(type);
        foreach (var property in
            from property in type.GetProperties()
            where toMap.Pairs.ContainsKey(property.Name)
            select property)
        {
            property.SetValue(mapped, MapValue(property.PropertyType, toMap[property.Name]));
        }

        foreach (var field in
            from field in type.GetFields()
            where toMap.Pairs.ContainsKey(field.Name)
            select field)
        {
            field.SetValue(mapped, MapValue(field.FieldType, toMap[field.Name]));
        }

        return mapped;
    }

    /// <summary>各要素を配列の要素型に対応付け、順序を維持する。配列以外の変換先は認めない。</summary>
    static Array MapArray(Type type, JsonArray toMap)
    {
        if (!type.IsArray || type.GetInterface("System.Collections.IList") is null)
        {
            throw new ArgumentException($"{type} can't map JsonArray.");
        }

        // IsArray guarantees the element type exists.
        var elementType = type.GetElementType()!;
        var mapped = Array.CreateInstance(elementType, toMap.Elements.Count);
        for (var i = 0; i < toMap.Elements.Count; i++)
        {
            mapped.SetValue(MapValue(elementType, toMap.Elements[i]), i);
        }

        return mapped;
    }

    /// <summary>nullは参照型・Nullable型でのみ許し、それ以外は種別に応じたCLR値を返す。</summary>
    static object? MapLiteral(Type type, JsonLiteral toMap) =>
        toMap.ValueType != LiteralType.Null
            ? toMap.Get()
        : type.IsClass || Nullable.GetUnderlyingType(type) is not null
            ? null
        : throw new ArgumentException($"{type} can't be null.");

    /// <summary>JSON値の種類に応じて変換を選ぶ。参照元にない数値型の強制変換は行わない。</summary>
    internal static object? MapValue(Type type, IJsonValue toMap) => toMap switch
    {
        JsonObject it => MapObject(type, it),
        JsonArray it => MapArray(type, it),
        JsonLiteral it => MapLiteral(type, it),
        _ => throw new ArgumentException("Cannot map vanilla IJSONValue.", nameof(toMap))
    };
}
