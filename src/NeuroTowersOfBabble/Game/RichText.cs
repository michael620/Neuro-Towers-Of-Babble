using System.Text.RegularExpressions;

namespace NeuroTowersOfBabble.Game;

internal static class RichText
{
    private static readonly Regex Sprite = new(@"<sprite=(\d+)[^>]*>", RegexOptions.Compiled);
    private static readonly Regex Tag = new(@"<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex Spaces = new(@"[ \t]+", RegexOptions.Compiled);

    /// <summary>Turns TextMeshPro rich text into plain text. Resource sprites 0/1/2 become wood/ore/crystal.</summary>
    public static string Strip(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var s = Sprite.Replace(text, m => m.Groups[1].Value switch
        {
            "0" => " wood ",
            "1" => " ore ",
            "2" => " crystal ",
            _ => " ",
        });
        s = Tag.Replace(s, "");
        return Spaces.Replace(s, " ").Replace(" \n", "\n").Replace("\n ", "\n").Trim();
    }

    public static string OneLine(string? text) => Strip(text).Replace("\r", "").Replace('\n', ' ');
}
