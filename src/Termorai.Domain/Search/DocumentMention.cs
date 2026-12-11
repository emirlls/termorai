using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Termorai.Search;

/// <summary>
/// Finds the documents a question names by title ("01 hizmet sözleşmesinde …" names "01-hizmet-sozlesmesi-v1"), so
/// a question about one contract is not answered from another contract with similar wording. Words are compared
/// without Turkish diacritics; a title word matches a question word it begins (Turkish adds suffixes), a word with
/// digits only an equal one, and version words such as "v1" may be left out. A title needs at least two words to be
/// recognized, so a generic one-word title ("Sözleşme") never narrows a question.
/// </summary>
public static partial class DocumentMention
{
    private const int MinTitleWords = 2;
    private const int MinPrefixLength = 3;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static bool IsMentioned(string question, string title)
    {
        var words = TitleWords(title);
        return words.Count >= MinTitleWords && AllMatch(words, Words(question));
    }

    /// <summary>
    /// The items whose title the question names, in their original order; a title whose words are all part of another
    /// named title ("Hizmet Sözleşmesi" next to "01-hizmet-sozlesmesi-v1") is left out as less specific.
    /// </summary>
    public static List<T> Mentioned<T>(string question, IReadOnlyList<T> items, Func<T, string> title)
    {
        var questionWords = Words(question);
        var named = items
            .Select(item => (Item: item, Words: TitleWords(title(item))))
            .Where(x => x.Words.Count >= MinTitleWords && AllMatch(x.Words, questionWords))
            .ToList();
        return named
            .Where(x => !named.Any(other => other.Words.Count > x.Words.Count && x.Words.IsSubsetOf(other.Words)))
            .Select(x => x.Item)
            .ToList();
    }

    private static bool AllMatch(HashSet<string> titleWords, IReadOnlyList<string> questionWords)
    {
        return titleWords.All(word => questionWords.Any(q => Matches(word, q)));
    }

    private static bool Matches(string titleWord, string questionWord)
    {
        return titleWord.Any(char.IsDigit) || titleWord.Length < MinPrefixLength
            ? questionWord == titleWord
            : questionWord.StartsWith(titleWord, StringComparison.Ordinal);
    }

    private static HashSet<string> TitleWords(string title)
    {
        return Words(title).Where(word => !VersionWord().IsMatch(word)).ToHashSet();
    }

    private static List<string> Words(string text)
    {
        var folded = new string(text.ToLower(Turkish).Select(Fold).ToArray());
        return NonWord().Split(folded).Where(word => word.Length > 0).ToList();
    }

    private static char Fold(char c) => c switch
    {
        'ç' => 'c',
        'ğ' => 'g',
        'ı' => 'i',
        'ö' => 'o',
        'ş' => 's',
        'ü' => 'u',
        'â' => 'a',
        'î' => 'i',
        'û' => 'u',
        _ => c
    };

    [GeneratedRegex(@"^v\d+$")]
    private static partial Regex VersionWord();

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWord();
}
