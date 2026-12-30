using System.Globalization;
using System.IO;
using VolleyballManager.Core.Resources;

namespace VolleyballManager.Wpf.Services;

/// <summary>A language the app can be shown in.</summary>
public record LanguageOption(string Code, string Name)
{
    public override string ToString() => Name;
}

/// <summary>
/// Chooses the language of the texts (Resources/Strings*.resx) and remembers the choice
/// in %LocalAppData%\VolleyballManager\language.txt.
/// To add a language: add Strings.&lt;code&gt;.resx in Core and one line to <see cref="Available"/>.
/// </summary>
public static class LanguageSettings
{
    public static IReadOnlyList<LanguageOption> Available { get; } = new[]
    {
        new LanguageOption("en", "English"),
        new LanguageOption("et", "Eesti")
    };

    private static string FilePath
    {
        get
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VolleyballManager");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "language.txt");
        }
    }

    /// <summary>The saved language, or English when nothing is saved yet.</summary>
    public static string Load()
    {
        try
        {
            string code = File.Exists(FilePath) ? File.ReadAllText(FilePath).Trim() : string.Empty;
            return Available.Any(l => l.Code == code) ? code : Available[0].Code;
        }
        catch (IOException)
        {
            return Available[0].Code;
        }
    }

    public static void Save(string code)
    {
        try
        {
            File.WriteAllText(FilePath, code);
        }
        catch (IOException)
        {
            // Not being able to save the choice is not a reason to stop the app.
        }
    }

    /// <summary>Switches the texts to the language. Dates and numbers keep the format of Windows.</summary>
    public static void Apply(string code)
    {
        var culture = new CultureInfo(code);
        Strings.Culture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }
}
