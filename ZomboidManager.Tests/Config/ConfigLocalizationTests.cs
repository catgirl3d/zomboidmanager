namespace ZomboidManager.Tests;

public class ConfigLocalizationTests
{
    [Theory]
    [InlineData("en", "Maximum players", "Players")]
    [InlineData("de", "Maximale Spieleranzahl", "Spieler")]
    public void IniEntries_UseSelectedLanguage(
        string language,
        string expectedDisplayName,
        string expectedCategory)
    {
        var raw = new Dictionary<string, string> { ["MaxPlayers"] = "32" };

        IniEntry entry = Assert.Single(IniManager.ParseToEntries(raw, language));

        Assert.Equal(expectedDisplayName, entry.DisplayName);
        Assert.Equal(expectedCategory, entry.Category);
    }

    [Theory]
    [InlineData("en", "Multiple hits on zombies", "Combat")]
    [InlineData("de", "Mehrfachtreffer bei Zombies", "Kampf")]
    public void SandboxEntries_UseSelectedLanguage(
        string language,
        string expectedDisplayName,
        string expectedCategory)
    {
        var raw = new Dictionary<string, string> { ["MultiHitZombies"] = "true" };

        IniEntry entry = Assert.Single(SandboxManager.ParseToEntries(raw, language));

        Assert.Equal(expectedDisplayName, entry.DisplayName);
        Assert.Equal(expectedCategory, entry.Category);
    }
}
