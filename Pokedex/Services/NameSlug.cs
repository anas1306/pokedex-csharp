using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Pokedex.Services;

public static class NameSlug
{
    // Turns what a person types ("Mr. Mime", "farfetch'd", "flabébé", "nidoran♀") into PokéAPI's slug form
    // ("mr-mime", "farfetchd", "flabebe", "nidoran-f"): lower case, accents and punctuation dropped, spaces to hyphens
    public static string Slug(string text)
    {
        string lower = text.Trim().ToLowerInvariant().Replace("♀", "-f").Replace("♂", "-m");
        var sb = new StringBuilder();
        foreach (char c in lower.Normalize(NormalizationForm.FormD)) {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) sb.Append(c);
            else if (c is ' ' or '-' or '_') sb.Append('-');
        }
        return Regex.Replace(sb.ToString(), "-+", "-").Trim('-');
    }
}
