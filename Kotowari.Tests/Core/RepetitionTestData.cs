using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>反復の要素として使う文字列入力と、各文字を値として返す子を用意します。</summary>
static class RepetitionTestData
{
    /// <summary>a、b、あ の順を繰り返し、指定した長さの入力を作ります。</summary>
    /// <param name="length">入力に含める文字の数。</param>
    internal static string CyclicText(int length)
    {
        const string pattern = "abあ";
        return new string(
            [
                .. from index in Enumerable.Range(0, length)
                   select pattern[index % pattern.Length]
            ]);
    }

    /// <summary>入力の英字や仮名を一文字ずつ読み、文字列の値を返す子を作ります。</summary>
    internal static ParserConverter<char, string> LettersAsStrings()
        => ConvertLetters(it => it.ToString());

    /// <summary>入力の文字を一文字ずつ読み、指定した文字の成功値だけを null にします。</summary>
    /// <param name="nullFor">読み取ったときに値として null を返す文字。</param>
    internal static ParserConverter<char, string?> NullableLetters(char nullFor)
        => ConvertLetters<string?>(it => it == nullFor ? null : it.ToString());

    /// <summary>同じ一文字の照合規則で読み、成功した文字を指定した値に変換します。</summary>
    /// <param name="convert">照合に成功した文字を結果値に変換する関数。</param>
    /// <typeparam name="T">変換後の成功値の型。</typeparam>
    static ParserConverter<char, T> ConvertLetters<T>(Func<char, T> convert)
        => ParserConverter.Create(new ConditionalCharParser(char.IsLetter), convert);

    /// <summary>a を読み、指定位置では解除するまで同じ例外を投げる子を用意します。</summary>
    /// <param name="throwAt">例外を投げる子の開始位置。</param>
    internal static (CallbackCharParser Child, InvalidOperationException Exception, Action DisableException)
        ArrangeThrowingA(int throwAt)
    {
        var exception = new InvalidOperationException();
        var throwException = true;
        var child =
            CallbackCharParser.ThrowAt(
                throwAt,
                () => throwException ? exception : null,
                current => (current == 'a', current, 1));
        return (child, exception, () => throwException = false);
    }
}
