using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>再帰先が取得された回数を観測するためのテストデータを用意します。</summary>
static class RecursiveParserTestData
{
    /// <summary>再帰先の取得順を記録し、その呼び出しで指定された子を返します。</summary>
    /// <typeparam name="T">子が解析して返す値の型。</typeparam>
    /// <param name="getParser">一から数えた取得回数を受け取り、その回に使う子を返す関数。</param>
    internal static (RecursiveParser<T> Parser, Func<int> CountCalls) ArrangeWithCountingGetter<T>(
        Func<int, Parser<T>> getParser)
    {
        var calls = 0;
        return (new(() => getParser(++calls)), () => calls);
    }
}
