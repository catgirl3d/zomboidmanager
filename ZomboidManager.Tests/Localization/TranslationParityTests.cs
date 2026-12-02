using System.Text.RegularExpressions;

namespace ZomboidManager.Tests;

public class TranslationParityTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            bool hasWebTranslations = File.Exists(Path.Combine(directory.FullName, "wwwroot", "js", "i18n.js"));
            bool hasBackendTranslations = File.Exists(Path.Combine(directory.FullName, "Localization", "AppLocalizer.cs"));
            if (hasWebTranslations && hasBackendTranslations)
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Repository root with source translation files not found.");
    }

    private static Dictionary<string, string> ReadDictionary(string name)
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "wwwroot", "js", "i18n.js"));
        int start = source.IndexOf($"const {name} = {{", StringComparison.Ordinal);
        Assert.True(start >= 0, $"Dictionary {name} not found.");

        int end = source.IndexOf("};", start, StringComparison.Ordinal);
        Assert.True(end > start, $"Dictionary {name} is not terminated.");

        string block = source[start..end];
        MatchCollection matches = Regex.Matches(
            block,
            @"""([^""]+)""\s*:\s*""((?:[^""\\]|\\.)*)""",
            RegexOptions.CultureInvariant);

        return matches.ToDictionary(
            match => match.Groups[1].Value,
            match => match.Groups[2].Value,
            StringComparer.Ordinal);
    }

    private static HashSet<string> UsedKeys()
    {
        string root = RepoRoot();
        string appJs = File.ReadAllText(Path.Combine(root, "wwwroot", "js", "app.js"));
        string html = File.ReadAllText(Path.Combine(root, "wwwroot", "index.html"));

        var keys = new HashSet<string>(StringComparer.Ordinal);

        foreach (Match match in Regex.Matches(
                     appJs,
                     @"\btr\(\s*""([^""]+)""",
                     RegexOptions.CultureInvariant))
        {
            keys.Add(match.Groups[1].Value);
        }

        foreach (Match match in Regex.Matches(
                     html,
                     @"data-i18n(?:-placeholder|-html)?=""([^""]+)""",
                     RegexOptions.CultureInvariant))
        {
            keys.Add(match.Groups[1].Value);
        }

        return keys;
    }

    [Fact]
    public void EnglishAndGermanDictionaries_HaveSameKeys()
    {
        Dictionary<string, string> en = ReadDictionary("EN");
        Dictionary<string, string> de = ReadDictionary("DE");

        string[] missingInGerman = en.Keys.Except(de.Keys).OrderBy(key => key, StringComparer.Ordinal).ToArray();
        string[] missingInEnglish = de.Keys.Except(en.Keys).OrderBy(key => key, StringComparer.Ordinal).ToArray();

        Assert.Empty(missingInGerman);
        Assert.Empty(missingInEnglish);
    }

    [Fact]
    public void EveryUsedKey_ExistsInBothDictionaries()
    {
        Dictionary<string, string> en = ReadDictionary("EN");
        Dictionary<string, string> de = ReadDictionary("DE");
        HashSet<string> used = UsedKeys();

        Assert.Empty(used.Except(en.Keys).OrderBy(key => key, StringComparer.Ordinal));
        Assert.Empty(used.Except(de.Keys).OrderBy(key => key, StringComparer.Ordinal));
    }

    [Fact]
    public void DictionaryValues_AreNotEmpty()
    {
        Dictionary<string, string> en = ReadDictionary("EN");
        Dictionary<string, string> de = ReadDictionary("DE");

        Assert.Empty(en.Where(pair => string.IsNullOrWhiteSpace(pair.Value)).Select(pair => pair.Key));
        Assert.Empty(de.Where(pair => string.IsNullOrWhiteSpace(pair.Value)).Select(pair => pair.Key));
    }

    [Fact]
    public void GermanPlaceholders_MatchEnglishPlaceholders()
    {
        Dictionary<string, string> en = ReadDictionary("EN");
        Dictionary<string, string> de = ReadDictionary("DE");

        foreach (KeyValuePair<string, string> pair in en)
        {
            Assert.True(de.ContainsKey(pair.Key), $"DE key missing: {pair.Key}");
            Assert.Equal(Placeholders(pair.Value), Placeholders(de[pair.Key]));
        }
    }

    private static string[] Placeholders(string value) =>
        Regex.Matches(value, @"\{[^{}]+\}", RegexOptions.CultureInvariant)
            .Select(match => match.Value)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();

    [Fact]
    public void EnglishUiSources_DoNotContainGermanText()
    {
        var german = new Regex(
            @"[äöüßÄÖÜ]|\b(Quelle|Workshop-IDs|Mod-IDs|INI-Dateien|Alle Dateien|Einträge|Semikolon|gehören|Trenner|Übersicht|Sonstiges|Allgemein|Netzwerk|Sicherheit|Spieler|Kampf|Fahrzeuge|Wetter|Krankheit|Leistung|Welt|Stunden|Minuten|Löschen|Speichern|Abbrechen)\b",
            RegexOptions.CultureInvariant);

        string root = RepoRoot();
        Assert.DoesNotMatch(german, File.ReadAllText(Path.Combine(root, "wwwroot", "js", "app.js")));
        Assert.DoesNotMatch(german, File.ReadAllText(Path.Combine(root, "wwwroot", "index.html")));

        foreach (string file in Directory.GetFiles(Path.Combine(root, "UI"), "*.cs"))
        {
            Assert.False(
                german.IsMatch(File.ReadAllText(file)),
                $"German text in UI source '{Path.GetFileName(file)}'.");
        }

        Dictionary<string, string> en = ReadDictionary("EN");
        foreach (KeyValuePair<string, string> pair in en)
        {
            Assert.False(
                german.IsMatch(pair.Value),
                $"German text in EN key '{pair.Key}': {pair.Value}");
        }
    }

    [Fact]
    public void CSharpEnglishAndGermanDictionaries_HaveSameKeys()
    {
        HashSet<string> en = ReadCSharpKeys("BuildEn()");
        HashSet<string> de = ReadCSharpKeys("BuildDe()");

        Assert.Empty(en.Except(de).OrderBy(key => key, StringComparer.Ordinal));
        Assert.Empty(de.Except(en).OrderBy(key => key, StringComparer.Ordinal));
    }

    [Fact]
    public void EveryUiKey_ExistsInCSharpDictionaries()
    {
        HashSet<string> en = ReadCSharpKeys("BuildEn()");
        HashSet<string> de = ReadCSharpKeys("BuildDe()");

        string uiDirectory = Path.Combine(RepoRoot(), "UI");
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (string file in Directory.GetFiles(uiDirectory, "MainForm*.cs"))
        {
            foreach (Match match in Regex.Matches(
                         File.ReadAllText(file),
                         @"\bUi\(\s*""([^""]+)""",
                         RegexOptions.CultureInvariant))
            {
                used.Add(match.Groups[1].Value);
            }
        }

        Assert.Empty(used.Except(en).OrderBy(key => key, StringComparer.Ordinal));
        Assert.Empty(used.Except(de).OrderBy(key => key, StringComparer.Ordinal));
    }

    private static HashSet<string> ReadCSharpKeys(string methodMarker)
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "Localization", "AppLocalizer.cs"));
        int start = source.IndexOf(methodMarker, StringComparison.Ordinal);
        Assert.True(start >= 0, $"C# dictionary marker {methodMarker} not found.");

        int end = source.IndexOf(".ToFrozenDictionary();", start, StringComparison.Ordinal);
        Assert.True(end > start, $"C# dictionary {methodMarker} is not terminated.");

        string block = source[start..end];
        string[] keys = Regex.Matches(block, @"\[""([^""]+)""\]\s*=", RegexOptions.CultureInvariant)
            .Select(match => match.Groups[1].Value)
            .ToArray();

        Assert.Equal(keys.Length, keys.Distinct(StringComparer.Ordinal).Count());
        return keys.ToHashSet(StringComparer.Ordinal);
    }
}
