using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Core;

/// <summary>候補を指定順に同じ開始位置から試し、最初の成功を返します。全候補が失敗すれば開始位置で失敗します。</summary>
/// <param name="parsers">順に試す候補。渡した配列の要素の差し替えは、その後の解析にも反映されます。</param>
/// <typeparam name="T">各候補に共通する成功値の型。</typeparam>
public class OrParser<T>(params Parser<T>[] parsers) : Parser<T>
{
    /// <summary>最初の成功で打ち切るため、呼び出し側が指定した優先順のまま保持する候補。</summary>
    Parser<T>[] Parsers { get; } = parsers;
    /// <summary>指定された空白規則で候補の内部を組み立てる処理。</summary>
    readonly Func<Parser<T>, Parser<T>>? prepareWhiteSpace;

    /// <summary>既存の候補配列と候補の空白設定を保持する選択を作ります。</summary>
    /// <param name="parsers">呼び出し元が差し替え可能な候補配列。</param>
    /// <param name="prepareWhiteSpace">候補の内部に空白規則を設定する処理。</param>
    OrParser(Parser<T>[] parsers, Func<Parser<T>, Parser<T>> prepareWhiteSpace) : this(parsers)
        => this.prepareWhiteSpace = prepareWhiteSpace;

    /// <summary>各候補へ空白規則を継承します。派生型は自身の解析を保ちます。</summary>
    internal override Parser<T> PrepareWhiteSpace<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace)
        => GetType() == typeof(OrParser<T>)
            ? new OrParser<T>(Parsers, parser => parser.PrepareWhiteSpace(whiteSpace))
            : this;

    /// <inheritdoc/>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out T parsed)
    {
        foreach (var parser in Parsers)
        {
            // 試す直前の準備なら候補配列の差し替えを反映でき、準備も最初の成功で打ち切れる。
            var candidate = prepareWhiteSpace is { } prepare ? prepare(parser) : parser;

            if (candidate.TryParseCore(start, out next, out parsed))
            {
                return true;
            }
        }
        next = start;
        parsed = default;
        return false;
    }
}
