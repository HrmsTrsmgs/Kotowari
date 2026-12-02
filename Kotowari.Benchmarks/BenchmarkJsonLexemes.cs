namespace Marimo.Kotowari.Benchmarks;

/// <summary>各比較用文法が文字列の本文と数値字句に使う文字の範囲を定める。</summary>
internal static class BenchmarkJsonLexemes
{
    /// <summary>文字列の本文に使える、引用符とバックスラッシュ以外の文字を判定する。</summary>
    internal static bool IsStringCharacter(char character) => character is not ('"' or '\\');

    /// <summary>数値の元の綴りに現れ得る数字・符号・小数点・指数記号を判定する。</summary>
    internal static bool IsNumberCharacter(char character)
        => char.IsDigit(character) || character is '-' or '+' or '.' or 'e' or 'E';
}
