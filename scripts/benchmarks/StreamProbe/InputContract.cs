using Marimo.Kotowari.Benchmarks.JsonParser;
using System.Security.Cryptography;
using System.Text;

namespace Marimo.Kotowari.Benchmarks.StreamProbe;

/// <summary>ストリーム比較で用いる固定入力と結果木の期待値。</summary>
/// <param name="Bytes">UTF-8のバイト数。</param>
/// <param name="Characters">全文消費時のカーソル位置となるUTF-16コード単位数。</param>
/// <param name="InputHash">ファイル全体のSHA-256。</param>
/// <param name="Nodes">ルートを含むJSON値の総数。</param>
/// <param name="TreeHash">ストリーム比較で定めた順序と型表現による結果木のSHA-256。</param>
sealed record InputContract(int Bytes, int Characters, string InputHash, int Nodes, string TreeHash)
{
    /// <summary>整形版と空白除去版で共通の結果木ハッシュ。</summary>
    const string OriginalTree = "296D36F91E84C72B0B013F8C40020A74142796C00E9E5A569D422D56FAFB142A";

    /// <summary>指定された比較入力に対応する検証条件を返す。</summary>
    /// <param name="input">original、minified、denseのいずれか。</param>
    /// <returns>入力と結果木の照合に使う固定値。</returns>
    /// <exception cref="ArgumentOutOfRangeException">未定義の入力名が指定された。</exception>
    internal static InputContract For(string input) =>
        input switch
        {
            "original" => new(
                4_172_062, 4_172_062, "DC87DD0FB85CB6F875AC336B70FEFC1E32BB1F284C8F6E011E0CB0256F9A354D",
                104_120, OriginalTree),
            "minified" => new(
                1_473_224, 1_473_224, "01322F8B91517BD4975C4FF54C2AD13162F40EF9B95CBCFF93480AB368E7E635",
                104_120, OriginalTree),
            "dense" => new(
                7_885_989, 3_691_685, "F6999BDB9273E9944920DF7DA4295EFDC7D934DF6F5CE1F385B6FE2FEC847AF9",
                131_074, "7851574F3DBA46F205AC45EFC5B13BB7903B4525DC5DDE538E4D54465BB2130A"),
            _ => throw new ArgumentOutOfRangeException(nameof(input))
        };

    /// <summary>読み込んだUTF-8の長さ、文字数、全バイトの一致を確認する。</summary>
    /// <param name="source">入力ファイルの内容。</param>
    /// <returns>照合した入力のSHA-256を大文字16進表記で返す。</returns>
    /// <exception cref="InvalidDataException">長さ、文字数またはハッシュが異なる。</exception>
    internal string VerifyInput(byte[] source)
    {
        var hash = Convert.ToHexString(SHA256.HashData(source));
        if (source.Length != Bytes || Encoding.UTF8.GetCharCount(source) != Characters || hash != InputHash)
        {
            throw new InvalidDataException("固定入力と一致しません。");
        }

        return hash;
    }

    /// <summary>全ノードの数と順序、オブジェクトのキー、値の種類と内容を照合する。</summary>
    /// <param name="root">解析に成功した文書の根。</param>
    /// <returns>実際に数えたノード数と、照合済みの結果木のSHA-256。</returns>
    /// <exception cref="InvalidDataException">未知のノードを含むか、ノード数またはハッシュが異なる。</exception>
    internal (int Nodes, string Hash) VerifyTree(JsonObject root)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer, Encoding.UTF8, leaveOpen: true);
        var nodes = WriteNode(writer, root);
        writer.Flush();
        buffer.Position = 0;
        var hash = Convert.ToHexString(SHA256.HashData(buffer));
        if (nodes != Nodes || hash != TreeHash)
        {
            throw new InvalidDataException("期待する結果木と一致しません。");
        }

        return (nodes, hash);
    }

    /// <summary>ストリーム比較の型タグ、要素数、列挙順、リテラルの種別と文字列表現を書き出す。</summary>
    /// <param name="writer">UTF-8の結果木用ライター。呼び出し元で破棄する。</param>
    /// <param name="value">子孫も含めて書き出すJSON値。</param>
    /// <returns>この値自身と子孫のノード数。キーは数えない。</returns>
    /// <exception cref="InvalidDataException">未定義の値の種類が含まれる。</exception>
    static int WriteNode(BinaryWriter writer, IJsonValue value)
    {
        var count = 1;
        switch (value)
        {
            case JsonObject obj:
                writer.Write((byte)1);
                writer.Write(obj.Pairs.Count);
                foreach (var pair in obj.Pairs)
                {
                    writer.Write(pair.Key);
                    count += WriteNode(writer, pair.Value);
                }
                break;
            case JsonArray array:
                writer.Write((byte)2);
                writer.Write(array.Elements.Count);
                foreach (var element in array.Elements)
                {
                    count += WriteNode(writer, element);
                }
                break;
            case JsonLiteral literal:
                writer.Write((byte)3);
                writer.Write((int)literal.ValueType);
                writer.Write(literal.Value is not null);
                if (literal.Value is not null)
                {
                    writer.Write(literal.Value);
                }
                break;
            default:
                throw new InvalidDataException("未定義のJSON値です。");
        }

        return count;
    }
}
