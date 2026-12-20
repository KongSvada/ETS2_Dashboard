using System.Globalization;

namespace ETS2Dashboard;

/// <summary>Language of texts the PC program shows itself (tray menu, balloons). The web pages translate themselves.</summary>
public static class AppText
{
    public static bool English { get; private set; }

    public static void Set(string? setting)
    {
        var s = (setting ?? "auto").ToLowerInvariant();
        if (s == "no" || s == "en") { English = s == "en"; return; }
        var ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        English = ui is not ("nb" or "nn" or "no");
    }

    /// <summary>Picks the Norwegian or the English text.</summary>
    public static string L(string no, string en) => English ? en : no;
}
