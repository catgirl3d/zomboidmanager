namespace ZomboidManager.Tests;

public class IniCatalogTests
{
    [Fact]
    public void Resolve_KnownKey_ReturnsCatalogMetadata()
    {
        IniCatalog.Meta meta = IniCatalog.Resolve("MaxPlayers", "32");

        Assert.Equal("Maximale Spieleranzahl", meta.DisplayName);
        Assert.Equal("Spieler", meta.Category);
        Assert.Equal("number", meta.InputType);
        Assert.Equal(10, meta.Order);
    }

    [Fact]
    public void Resolve_UnknownPortKey_InfersNetworkNumberField()
    {
        IniCatalog.Meta meta = IniCatalog.Resolve("CustomQueryPort", "16261");

        Assert.Equal("Custom Query Port", meta.DisplayName);
        Assert.Equal("Netzwerk", meta.Category);
        Assert.Equal("number", meta.InputType);
        Assert.Equal(500, meta.Order);
    }

    [Theory]
    [InlineData("AdminPassword", "secret", "Sicherheit", "password")]
    [InlineData("SomeFlag", "true", "Sonstiges", "checkbox")]
    [InlineData("MaxZombies", "100", "Kampf & PvP", "number")]
    public void Resolve_UnknownKey_InfersCategoryAndInputType(
        string key,
        string value,
        string expectedCategory,
        string expectedInputType)
    {
        IniCatalog.Meta meta = IniCatalog.Resolve(key, value);

        Assert.Equal(expectedCategory, meta.Category);
        Assert.Equal(expectedInputType, meta.InputType);
    }

    [Fact]
    public void CategorySortIndex_UsesCatalogOrder_AndUnknownLast()
    {
        Assert.Equal(0, IniCatalog.CategorySortIndex("Mods & Workshop"));
        Assert.Equal(999, IniCatalog.CategorySortIndex("Unknown"));
    }

    [Fact]
    public void PrettifyKey_InsertsSpaceBeforeCapital()
    {
        Assert.Equal("Max Players", IniCatalog.PrettifyKey("MaxPlayers"));
        Assert.Equal(string.Empty, IniCatalog.PrettifyKey(""));
    }
}
