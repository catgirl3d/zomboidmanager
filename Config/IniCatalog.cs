namespace ZomboidManager;

/// <summary>
/// Human-readable labels + categories for Project Zomboid server.ini keys.
/// Labels are resolved per UI language; unknown keys fall back to a prettified key.
/// </summary>
public static class IniCatalog
{
    public sealed record Meta(string DisplayName, string Category, string InputType = "text", int Order = 100);

    private sealed record Entry(string En, string De, string CategoryKey, string InputType, int Order);

    private sealed record Category(string Key, string En, string De);

    private static readonly Category[] Categories =
    [
        new("mods", "Mods & Workshop", "Mods & Workshop"),
        new("general", "General", "Allgemein"),
        new("network", "Network", "Netzwerk"),
        new("security", "Security", "Sicherheit"),
        new("players", "Players", "Spieler"),
        new("combat", "Combat & PvP", "Kampf & PvP"),
        new("chat", "Chat", "Chat"),
        new("world", "World & Spawn", "Welt & Spawn"),
        new("steam", "Steam", "Steam"),
        new("performance", "Performance", "Leistung"),
        new("other", "Other", "Sonstiges")
    ];

    private static readonly Dictionary<string, Entry> Map = new(StringComparer.OrdinalIgnoreCase)
    {
        // General / server
        ["PublicName"] = new("Public server name", "Öffentlicher Servername", "general", "text", 10),
        ["PublicDescription"] = new("Server description", "Serverbeschreibung", "general", "text", 20),
        ["Open"] = new("Server listed publicly", "Server ist öffentlich gelistet", "general", "checkbox", 30),
        ["PauseEmpty"] = new("Pause world when empty", "Spielwelt pausiert ohne Spieler", "general", "checkbox", 40),
        ["SaveWorldEveryMinutes"] = new("Save world every X minutes", "Welt speichern alle X Minuten", "general", "number", 50),
        ["ServerWelcomeMessage"] = new("Welcome message", "Willkommensnachricht", "general", "text", 60),
        ["ResetID"] = new("Reset ID (world reset identifier)", "Reset-ID (Welt-Reset Kennung)", "general", "number", 70),
        ["ServerPlayerID"] = new("Server player ID", "Server-Spieler-ID", "general", "number", 80),

        // Network
        ["DefaultPort"] = new("Default port (UDP)", "Standard-Port (UDP)", "network", "number", 10),
        ["UDPPort"] = new("UDP port", "UDP-Port", "network", "number", 20),
        ["SteamPort1"] = new("Steam port 1", "Steam Port 1", "network", "number", 30),
        ["SteamPort2"] = new("Steam port 2", "Steam Port 2", "network", "number", 40),
        ["MaxPlayers"] = new("Maximum players", "Maximale Spieleranzahl", "players", "number", 10),
        ["MaxAccountsPerUser"] = new("Max accounts per Steam user", "Max. Accounts pro Steam-User", "players", "number", 20),
        ["PingLimit"] = new("Ping limit (ms)", "Ping-Limit (ms)", "network", "number", 50),
        ["UPnP"] = new("Enable UPnP", "UPnP aktivieren", "network", "checkbox", 60),

        // Security / RCON
        ["Password"] = new("Server password", "Server-Passwort", "security", "password", 10),
        ["PasswordRequired"] = new("Password required", "Passwort erforderlich", "security", "checkbox", 15),
        ["RCONPort"] = new("RCON port", "RCON-Port", "security", "number", 20),
        ["RCONPassword"] = new("RCON password", "RCON-Passwort", "security", "password", 30),
        ["DoLuaChecksum"] = new("Verify Lua checksum", "Lua-Checksum prüfen", "security", "checkbox", 40),
        ["DenyLoginOnOverloadedServer"] = new("Deny login when overloaded", "Login bei Überlastung ablehnen", "security", "checkbox", 50),
        ["KickFastPlayers"] = new("Kick fast players", "Zu schnelle Spieler kicken", "security", "checkbox", 60),
        ["AntiCheatProtectionType"] = new("Anti-cheat protection type", "Anti-Cheat Schutztyp", "security", "number", 70),
        ["AntiCheatProtectionType2"] = new("Anti-cheat protection type 2", "Anti-Cheat Schutztyp 2", "security", "number", 71),
        ["AntiCheatProtectionType3"] = new("Anti-cheat protection type 3", "Anti-Cheat Schutztyp 3", "security", "number", 72),

        // PvP / chat
        ["PVP"] = new("PvP enabled", "PvP aktiviert", "combat", "checkbox", 10),
        ["PVPLogToChat"] = new("PvP log to chat", "PvP-Log in den Chat", "combat", "checkbox", 20),
        ["PVPLogToFile"] = new("PvP log to file", "PvP-Log in Datei", "combat", "checkbox", 30),
        ["SafetySystem"] = new("Safety system (PvP protection)", "Sicherheitssystem (PvP-Schutz)", "combat", "checkbox", 40),
        ["ShowSafety"] = new("Show safety status", "Sicherheitsstatus anzeigen", "combat", "checkbox", 50),
        ["SafetyToggleTimer"] = new("Safety toggle time (sec.)", "Sicherheits-Umschaltzeit (Sek.)", "combat", "number", 60),
        ["SafetyCooldownTimer"] = new("Safety cooldown (sec.)", "Sicherheits-Abklingzeit (Sek.)", "combat", "number", 70),
        ["SafetyDisconnectDelay"] = new("Safety disconnect delay", "Sicherheits-Disconnect-Verzögerung", "combat", "number", 80),
        ["GlobalChat"] = new("Global chat", "Globaler Chat", "chat", "checkbox", 10),
        ["ChatStreams"] = new("Chat streams", "Chat-Kanäle", "chat", "text", 20),
        ["DiscordEnable"] = new("Discord integration", "Discord-Integration", "chat", "checkbox", 30),
        ["DiscordToken"] = new("Discord bot token", "Discord Bot-Token", "chat", "password", 40),
        ["DiscordChannel"] = new("Discord channel", "Discord Kanal", "chat", "text", 50),

        // Player display
        ["DisplayUserName"] = new("Show player names", "Spielernamen anzeigen", "players", "checkbox", 30),
        ["ShowFirstAndLastName"] = new("Show first and last names", "Vor- und Nachnamen anzeigen", "players", "checkbox", 40),
        ["UsernameDisguises"] = new("Allow name disguises", "Namens-Verkleidungen erlauben", "players", "checkbox", 50),
        ["HideDisguisedUserName"] = new("Hide disguised names", "Verkleidete Namen verstecken", "players", "checkbox", 60),
        ["MouseOverToSeeDisplayName"] = new("Show names on mouse over", "Anzeigenamen bei Mauszeigerkontakt anzeigen", "players", "checkbox", 70),

        // Spawn / map
        ["Map"] = new("Maps", "Karten / Maps", "world", "text", 10),
        ["SpawnPoint"] = new("Spawn point (x,y,z)", "Spawn-Punkt (x,y,z)", "world", "text", 20),
        ["SpawnItems"] = new("Spawn items", "Spawn-Gegenstände", "world", "text", 30),
        ["PlayerRespawnWithSelf"] = new("Respawn at own corpse", "Respawn bei eigener Leiche", "world", "checkbox", 40),
        ["PlayerRespawnWithOther"] = new("Respawn at another corpse", "Respawn bei fremder Leiche", "world", "checkbox", 50),
        ["HoursForLootRespawn"] = new("Hours until loot respawn", "Stunden bis Loot-Respawn", "world", "number", 60),
        ["MaxItemsForLootRespawn"] = new("Max items for loot respawn", "Max. Items für Loot-Respawn", "world", "number", 70),
        ["ConstructionPreventsLootRespawn"] = new("Construction prevents loot respawn", "Bauten verhindern Loot-Respawn", "world", "checkbox", 80),

        ["WorkshopItems"] = new("Workshop IDs (Steam)", "Workshop-IDs (Steam)", "mods", "modlist", 10),
        ["Mods"] = new("Mod IDs (game)", "Mod-IDs (Spiel)", "mods", "modlist", 20),

        // Steam
        ["SteamScoreboard"] = new("Steam scoreboard", "Steam Scoreboard", "steam", "checkbox", 10),
        ["SteamVAC"] = new("Steam VAC", "Steam VAC", "steam", "checkbox", 20),

        // Performance
        ["FastForwardMultiplier"] = new("Fast-forward multiplier", "Zeitraffer-Multiplikator", "performance", "number", 20),
        ["NightLengthModifier"] = new("Night length modifier", "Nachtlänge-Modifikator", "performance", "number", 30),

        // Combat-related mods that may appear in server.ini
        ["MultiHitZombies"] = new("Multiple hits on zombies", "Mehrfachtreffer bei Zombies", "combat", "checkbox", 5),
        ["AttackBlockMovements"] = new("Attacks block movement", "Angriff blockiert Bewegung", "combat", "checkbox", 6),
        ["MeleeHitReaction"] = new("Melee hit reaction", "Nahkampf-Trefferreaktion", "combat", "text", 7)
    };

    public static IReadOnlyCollection<string> KnownKeys => Map.Keys;

    public static Meta Resolve(string key, string value, string? language)
    {
        string lang = AppLocalizer.NormalizeLanguage(language);
        if (Map.TryGetValue(key, out Entry? entry))
        {
            return new Meta(
                lang == "de" ? entry.De : entry.En,
                CategoryName(entry.CategoryKey, lang),
                entry.InputType,
                entry.Order);
        }

        string categoryKey = "other";
        string inputType = "text";
        bool isBool = string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                      || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);

        if (key.Contains("Port", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Minutes", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Timer", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Hours", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Max", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Limit", StringComparison.OrdinalIgnoreCase))
        {
            inputType = "number";
            if (key.Contains("Port", StringComparison.OrdinalIgnoreCase))
                categoryKey = "network";
        }

        if (key.Contains("Password", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Passwd", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Token", StringComparison.OrdinalIgnoreCase))
        {
            categoryKey = "security";
            inputType = "password";
        }

        if (key.Equals("WorkshopItems", StringComparison.OrdinalIgnoreCase)
            || key.Equals("Mods", StringComparison.OrdinalIgnoreCase))
        {
            categoryKey = "mods";
            inputType = "modlist";
        }
        else if (key.Contains("Workshop", StringComparison.OrdinalIgnoreCase))
        {
            // Non-ID workshop-related leftovers → Steam
            categoryKey = "steam";
        }
        else if (key.Contains("Mod", StringComparison.OrdinalIgnoreCase)
                 && !key.Contains("Mode", StringComparison.OrdinalIgnoreCase))
        {
            // Avoid dumping unrelated *Mod* keys into Mods & Workshop
            categoryKey = "general";
        }

        if (key.Contains("PVP", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Hit", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Combat", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Weapon", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Zombie", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Safety", StringComparison.OrdinalIgnoreCase))
        {
            categoryKey = "combat";
        }

        if (isBool)
            inputType = "checkbox";

        return new Meta(PrettifyKey(key), CategoryName(categoryKey, lang), inputType, 500);
    }

    public static int CategorySortIndex(string category, string? language)
    {
        string lang = AppLocalizer.NormalizeLanguage(language);
        for (int index = 0; index < Categories.Length; index++)
        {
            Category candidate = Categories[index];
            string name = lang == "de" ? candidate.De : candidate.En;
            if (string.Equals(name, category, StringComparison.OrdinalIgnoreCase))
                return index;
        }

        return 999;
    }

    public static string PrettifyKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return key;

        var chars = new List<char> { key[0] };
        for (int i = 1; i < key.Length; i++)
        {
            char c = key[i];
            if (char.IsUpper(c) && !char.IsUpper(key[i - 1]))
                chars.Add(' ');
            chars.Add(c);
        }

        return new string(chars.ToArray());
    }

    private static string CategoryName(string key, string lang)
    {
        foreach (Category category in Categories)
        {
            if (string.Equals(category.Key, key, StringComparison.OrdinalIgnoreCase))
                return lang == "de" ? category.De : category.En;
        }

        return lang == "de" ? "Sonstiges" : "Other";
    }
}
