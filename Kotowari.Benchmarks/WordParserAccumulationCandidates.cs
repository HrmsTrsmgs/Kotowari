using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>語と照合条件を固定し、指定された文字収集方式だけを切り替える。</summary>
internal static class WordParserAccumulationCandidates
{
    /// <summary>半角空白を語の前後で読み飛ばす候補を作る。</summary>
    /// <param name="strategy">測定する文字収集方式。</param>
    /// <param name="word">順に照合する語。</param>
    /// <param name="ignoreCase">大文字と小文字を区別しない場合はtrue。</param>
    /// <returns>指定の条件で単語を解析する測定用パーサー。</returns>
    /// <exception cref="ArgumentOutOfRangeException">定義されていない収集方式を指定した場合。</exception>
    internal static WordParserAccumulationParser Create(
        WordParserAccumulationStrategy strategy, string word, bool ignoreCase = false)
        => Create(strategy, word, ignoreCase, new CharParser(' '));

    /// <summary>指定された空白規則を使い、大文字と小文字を区別して照合する候補を作る。</summary>
    /// <param name="strategy">測定する文字収集方式。</param>
    /// <param name="word">順に照合する語。</param>
    /// <param name="whiteSpace">語の前後で繰り返す、成功時に入力を進める空白規則。</param>
    /// <returns>指定の条件で単語を解析する測定用パーサー。</returns>
    /// <exception cref="ArgumentOutOfRangeException">定義されていない収集方式を指定した場合。</exception>
    internal static WordParserAccumulationParser Create(
        WordParserAccumulationStrategy strategy, string word, Parser<char> whiteSpace)
        => Create(strategy, word, false, whiteSpace);

    /// <summary>指定された語・照合条件を、選択した文字収集方式に渡して候補を作る。</summary>
    /// <param name="strategy">測定する文字収集方式。</param>
    /// <param name="word">順に照合する語。</param>
    /// <param name="ignoreCase">大文字と小文字を区別しない場合はtrue。</param>
    /// <param name="whiteSpace">語の前後で繰り返す、成功時に入力を進める空白規則。</param>
    /// <returns>指定の条件で単語を解析する測定用パーサー。</returns>
    /// <exception cref="ArgumentOutOfRangeException">定義されていない収集方式を指定した場合。</exception>
    internal static WordParserAccumulationParser Create(
        WordParserAccumulationStrategy strategy, string word, bool ignoreCase, Parser<char> whiteSpace)
        => strategy switch
        {
            WordParserAccumulationStrategy.List => new ListWordParser(word, ignoreCase, whiteSpace),
            WordParserAccumulationStrategy.ListCapacity => new CapacityListWordParser(word, ignoreCase, whiteSpace),
            WordParserAccumulationStrategy.StringBuilder => new StringBuilderWordParser(word, ignoreCase, whiteSpace),
            WordParserAccumulationStrategy.StringBuilderCapacity => new CapacityStringBuilderWordParser(word, ignoreCase, whiteSpace),
            WordParserAccumulationStrategy.Array => new ArrayWordParser(word, ignoreCase, whiteSpace),
            WordParserAccumulationStrategy.DeferredArray => new DeferredArrayWordParser(word, ignoreCase, whiteSpace),
            WordParserAccumulationStrategy.StackBuffer => new StackBufferWordParser(word, ignoreCase, whiteSpace),
            _ => throw new ArgumentOutOfRangeException(nameof(strategy))
        };
}
