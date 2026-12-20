using Marimo.Kotowari.Benchmarks.JsonParser;
using Marimo.Kotowari.Core;
using System.Reflection;
using System.Text;

namespace Marimo.Kotowari.Benchmarks.StreamProbe;

/// <summary>固定した入力を呼び出しごとに新しいストリームから読み、JSONサンプルの文法で解析する。</summary>
/// <param name="source">計時前に読み込み済みの入力。呼び出し元は解析中に変更しない。</param>
/// <param name="utf8">trueならUTF-8を直接解析し、falseなら全文を文字列に復号してから解析する。</param>
/// <param name="expectedLength">すべての解析で消費すべき入力全体のUTF-16コード単位数。</param>
sealed class StreamParser(byte[] source, bool utf8, int expectedLength)
{
    /// <summary>JSONサンプルの公開Parseと同じ文書パーサー。カーソル入力でも文法と値生成を共有する。</summary>
    static readonly Parser<JsonObject> document =
        typeof(Json).GetField("Document", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as Parser<JsonObject>
        ?? throw new InvalidOperationException("JSONサンプルの文書パーサーを取得できません。");

    /// <summary>従来のストリーム比較と同じ呼び出し方でUTF-8のカーソルを生成する。</summary>
    static readonly Func<Stream, Cursol> fromUtf8 = Cursol.FromUtf8;

    /// <summary>入力を最後まで解析し、結果木を走査せずに返す。</summary>
    /// <returns>今回の解析で生成したJSONオブジェクト。</returns>
    /// <exception cref="InvalidDataException">解析に失敗したか、入力を最後まで消費しなかった。</exception>
    internal JsonObject Parse() => Parse(out _);

    /// <summary>入力を最初から解析し、成功と全文消費を確認して結果と終了位置を返す。</summary>
    /// <param name="consumed">解析で実際に消費したUTF-16コード単位数。</param>
    /// <returns>今回の解析で生成したJSONオブジェクト。</returns>
    /// <exception cref="InvalidDataException">解析に失敗したか、入力を最後まで消費しなかった。</exception>
    internal JsonObject Parse(out int consumed)
    {
        var result = document.Parse(ReadInput());
        consumed = result.Cursol.Index;
        if (!result.IsSuccess || consumed != expectedLength)
        {
            throw new InvalidDataException("全文を解析できませんでした。");
        }

        return result.Parsed;
    }

    /// <summary>毎回、新しい読み取り専用ストリームから入力を読み取り、ストリームを閉じる。</summary>
    /// <returns>独自に保持したバイト列または復号済みの文字列の先頭を指すカーソル。</returns>
    Cursol ReadInput()
    {
        using var stream = new MemoryStream(source, 0, source.Length, writable: false, publiclyVisible: false);
        if (utf8)
        {
            return fromUtf8(stream);
        }

        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        return new Cursol(Encoding.UTF8.GetString(bytes));
    }
}
