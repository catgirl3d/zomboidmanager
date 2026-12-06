using System.Collections.Frozen;

namespace ZomboidManager;

/// <summary>English and German UI strings for backend / WebView messages.</summary>
public static class AppLocalizer
{
    private static readonly FrozenDictionary<string, string> En = BuildEn();
    private static readonly FrozenDictionary<string, string> De = BuildDe();

    public static string NormalizeLanguage(string? lang) =>
        string.Equals(lang, "de", StringComparison.OrdinalIgnoreCase) ? "de" : "en";

    public static string Get(string? lang, string key)
    {
        string normalized = NormalizeLanguage(lang);
        if (normalized == "de" && De.TryGetValue(key, out string? de))
            return de;
        if (En.TryGetValue(key, out string? en))
            return en;
        return key;
    }

    public static string Format(string? lang, string key, params object[] args)
    {
        string format = Get(lang, key);
        try
        {
            return string.Format(format, args);
        }
        catch
        {
            return format;
        }
    }

    private static FrozenDictionary<string, string> BuildEn() =>
        new Dictionary<string, string>
        {
            // SteamCMD update
            ["steamcmd.downloadOffer"] = "SteamCMD is required for this action. Download it now?",
            ["steamcmd.downloading"] = "Downloading SteamCMD… {0}%",
            ["steamcmd.extracting"] = "Extracting SteamCMD…",
            ["steamcmd.bootstrapping"] = "Initializing SteamCMD (first launch)…",
            ["steamcmd.selfUpdate"] = "SteamCMD is updating itself…",
            ["steamcmd.installed"] = "SteamCMD is ready.",
            ["steamcmd.installFailed"] = "SteamCMD installation failed: {0}",
            ["steamcmd.downloadBusy"] = "A SteamCMD download is already running.",
            ["steamcmd.installBlocked"] =
                "SteamCMD cannot be installed while a server update, Workshop download, or server operation is running.",
            ["steamcmd.installCancelled"] = "SteamCMD installation cancelled.",
            ["steamcmd.searching"] = "Looking for SteamCMD…",
            ["steamcmd.notInstalled"] = "SteamCMD is not installed. Use Download SteamCMD in Settings → Paths.",
            ["steamcmd.alreadyRunning"] = "A server update is already running.",
            ["steamcmd.blockedByMaintenance"] =
                "Cannot update the server while a start, stop, or restart is in progress.",
            ["steamcmd.confirm"] =
                "Check and update to the latest B42 Stable branch. If needed, the server will be stopped. Continue?",
            ["steamcmd.checking"] = "Checking B42 Stable update…",
            ["steamcmd.serverPathMissing"] = "Server path not configured.",
            ["steamcmd.stoppingServer"] = "Stopping server for update…",
            ["steamcmd.stopFailed"] = "Server could not be stopped safely; update aborted.",
            ["close.stopFailed"] = "Stop & Close failed: {0}",
            ["steamcmd.stopUnverified"] = "Could not verify that the server stopped; update aborted.",
            ["steamcmd.running"] = "SteamCMD update running…",
            ["steamcmd.couldNotStart"] = "SteamCMD could not be started.",
            ["steamcmd.finished"] = "B42 Stable update finished.",
            ["steamcmd.finishedStartServer"] = " Start the server once to verify the version in the log.",
            ["steamcmd.finishedVersion"] = " Version: {0}.",
            ["steamcmd.errorCode"] = "SteamCMD error (code {0}).",
            ["steamcmd.failed"] = "Update failed: {0}",
            ["steamcmd.toastUpToDate"] = "Server is already up to date.",
            ["steamcmd.toastSuccess"] = "Server updated successfully!",
            ["steamcmd.statusInProgress"] = "Update in progress…",
            ["steamcmd.statusChecking"] = "Checking for updates…",
            ["steamcmd.statusStopping"] = "Stopping server…",
            ["steamcmd.statusRunning"] = "Running SteamCMD update…",
            ["steamcmd.checkUnclear"] = "Could not verify update status — update will run.",
            ["steamcmd.upToDate"] =
                "B42 Stable is up to date (Steam: already installed). Start the server once to see the version in the log.",
            ["steamcmd.upToDateVersion"] = "B42 Stable is up to date (version {0}).",
            ["steamcmd.updateStarting"] = "B42 Stable update will start (version {0})…",
            ["steamcmd.updateStartingNoVersion"] = "B42 Stable update will start…",
            ["steamcmd.branchMismatch"] = "Installed branch is beta {0}, target is {1}.",
            ["steamcmd.branch.b42Stable"] = "B42 Stable",
            ["steamcmd.branch.build41"] = "Build 41",
            ["steamcmd.branch.b42Unstable"] = "B42 Unstable (42.19)",
            ["steamcmd.branch.beta"] = "beta {0}",

            // Settings / general
            ["settings.saved"] = "Settings saved.",
            ["settings.zomboidAutoDetected"] = "Auto: {0} (from {1})",
            ["settings.zomboidAutoPending"] = "Auto: {0} (from {1}; folder not created yet)",
            ["settings.zomboidAutoNotFound"] = "Auto: data folder not detected yet.",
            ["settings.zomboidExplicitMissing"] = "Configured data folder is not available: {0}",
            ["settings.zomboidExplicitMissingSuggestion"] =
                "Configured data folder is not available: {0}. Detected: {1} ({2})",
            ["settings.zomboidInstallFolder"] =
                "The configured folder looks like the server install folder. Detected data folder: {0} ({1})",
            ["settings.zomboidInstallFolderNoSuggestion"] =
                "The configured folder looks like the server install folder; no data folder was detected automatically.",
            ["settings.zomboidAmbiguousAuto"] =
                "Several possible data folders were found. Select the correct one with Browse.",
            ["settings.zomboidAutoEnabled"] = "Zomboid data folder: automatic detection enabled.",
            ["settings.steamCmdPathSaved"] = "SteamCMD path saved: {0}",
            ["settings.steamCmdPathSaveFailed"] = "The SteamCMD path could not be saved: {0}",
            ["settings.zomboidManualOverride"] =
                "Manual data folder. Use auto to detect it from the server folder.",
            ["settings.zomboidMatchesAuto"] =
                "This folder matches the auto-detected data folder.",
            ["settings.zomboidSource.actualCachedir"] = "server command line",
            ["settings.zomboidSource.startBat"] = "start BAT",
            ["settings.zomboidSource.explicit"] = "manual selection",
            ["settings.zomboidSource.userPath"] = "Zomboid user path",
            ["settings.zomboidSource.ini"] = "loaded INI",
            ["settings.zomboidSource.portable"] = "server folder",
            ["settings.zomboidSource.sibling"] = "nearby Zomboid folder",
            ["settings.zomboidSource.userProfile"] = "user profile",
            ["settings.zomboidSource.none"] = "unknown",
            ["hours.saved"] = "Hours saved: {0}",
            ["hours.none"] = "(none)",

            // Server control
            ["server.alreadyOnline"] = "Server already appears online (Java process detected). Press Stop first, then Start.",
            ["server.starting"] = "Starting: {0}",
            ["server.consoleOpened"] = "Server console opened (PID {0}).",
            ["server.startFailed"] = "Start failed: {0}",
            ["server.stoppingRcon"] = "Stopping via RCON quit...",
            ["server.stopCompleted"] = "Stop completed.",
            ["server.startBatMissing"] = "Start file not found. Configure Server folder + Start .bat in Settings.",
            ["server.alreadyOnlineShort"] = "Server already online. Press Stop first, then Start.",
            ["server.startRequested"] = "Server start requested — console window should open.",
            ["server.startedMarkerTimeout"] =
                "Timed out waiting for *** SERVER STARTED *** (20 min) — server may have failed to finish booting.",
            ["server.startedMarkerWatchFailed"] = "Server-start watch failed: {0}",
            ["server.readinessUnverified"] =
                "Server readiness was not confirmed. Checked logs: {0}",
            ["server.readinessUnverifiedNoLogs"] =
                "Server readiness was not confirmed; no log files were found.",
            ["server.processExited"] = "[server process exited]",
            ["server.consoleExited"] = "[server console closed; Java process is still running]",
            ["server.noRestartYet"] = "No restart in this session yet",

            // RCON
            ["rcon.noResponse"] = "No response from server.",
            ["rcon.connectionOk"] = "Connection successful",
            ["rcon.noCommand"] = "No command entered.",
            ["rcon.emptyResponse"] = "(empty response)",
            ["rcon.noRconResponse"] = "No RCON response.",
            ["rcon.prefix"] = "RCON: {0}",
            ["rcon.response"] = "RCON response: {0}",

            // Config / INI
            ["config.noIniLoaded"] = "No INI loaded. Please load a server.ini in the Config tab first.",
            ["config.iniSaved"] = "Configuration saved!",
            ["config.iniChangedOnDisk"] =
                "server.ini was changed outside the editor (for example by the Mod Manager). Nothing was saved. Reload the file, then apply your changes again.",
            ["config.error"] = "Error: {0}",
            ["config.dialogError"] = "Dialog error: {0}",
            ["config.sandboxSaved"] = "SandboxVars saved.",
            ["config.sandboxNotFound"] =
                "SandboxVars.lua not found. Set Zomboid data path and load a server.ini first.",
            ["config.profileSaved"] = "Profile '{0}' saved.",
            ["config.profileApplied"] = "Profile '{0}' applied.",
            ["config.profileRenamed"] = "Profile renamed to '{0}'.",
            ["config.profileDeleted"] = "Profile deleted.",
            ["config.noBatFound"] = "No .bat files found — please select the startup file manually.",
            ["config.startBatAuto"] = "Startup file auto-detected: {0}",
            ["config.multipleBat"] = "Multiple .bat files found — please select the startup file manually.",

            // File dialogs
            ["dialog.sandboxVars"] = "Select SandboxVars.lua",
            ["dialog.serverIni"] = "Select Project Zomboid server configuration",
            ["dialog.serverFolder"] = "Select Project Zomboid server folder (folder with StartServer64.bat)",
            ["dialog.zomboidData"] = "Select Zomboid data folder (folder with 'Server' subfolder, e.g. …\\Zomboid)",
            ["dialog.logFile"] = "Open log file",
            ["dialog.startBat"] = "Select server startup .bat file",
            ["dialog.luaFiles"] = "Lua files",
            ["dialog.iniFiles"] = "INI files",
            ["dialog.batFiles"] = "Batch files",
            ["dialog.logFiles"] = "Log files",
            ["dialog.allFiles"] = "All files",

            // Backup
            ["backup.cancelRequested"] = "Backup cancel requested.",
            ["backup.scheduleSaved"] = "Backup schedule saved.",
            ["backup.alreadyRunning"] = "A backup is already in progress.",
            ["backup.scheduledTriggered"] = "Scheduled backup triggered.",
            ["backup.oneTimeDisabled"] = "One-time backup schedule disabled after run.",
            ["backup.completed"] = "Scheduled backup completed: {0}",
            ["backup.resultCreated"] = "Backup created ({0} files → {1}).",
            ["backup.cancelled"] = "Scheduled backup cancelled.",
            ["backup.cancelledMessage"] = "Backup cancelled.",
            ["backup.failed"] = "Scheduled backup failed: {0}",

            // Broadcast
            ["broadcast.saved"] = "Broadcast messages saved.",
            ["broadcast.invalidSlot"] = "Invalid broadcast slot.",
            ["broadcast.emptyMessage"] = "Message text is empty.",
            ["broadcast.serverOffline"] = "Server offline — message not sent.",
            ["broadcast.sentNow"] = "Slot {0} sent now.",
            ["broadcast.rconFailed"] = "RCON send failed.",
            ["broadcast.logSendNowCommand"] = "Broadcast slot {0} send-now: {1}",
            ["broadcast.logSentNowUnchanged"] = "Broadcast slot {0} sent now (schedule unchanged).",
            ["broadcast.logSendNowFailed"] = "Broadcast slot {0} send-now failed: {1}",
            ["broadcast.logSkippedOffline"] = "Broadcast slot {0} skipped (server offline).",
            ["broadcast.logFailedRcon"] = "Broadcast slot {0} failed (RCON): {1}",
            ["broadcast.logSent"] = "Broadcast slot {0} sent.",
            ["broadcast.logFailed"] = "Broadcast slot {0} failed: {1}",

            // Mod updates
            ["mods.autoRestartSaved"] = "Mod Update Auto-Restart settings saved.",
            ["mods.noWorkshopIds"] = "No Workshop IDs configured (load a server.ini in Config first).",
            ["mods.noUpdates"] = "No mod updates detected.",
            ["mods.updated"] = "Mods updated: {0}",
            ["mods.checkFailed"] = "Mod update check failed: {0}",
            ["mods.restartDeferredMaintenance"] =
                "Mod updates found ({0}). The restart is pending until the server is started or restarted.",
            ["mods.restartDeferredOffline"] =
                "Mod updates found ({0}). The server is offline; the restart will wait until the server is started.",
            ["mods.restartDeferredRcon"] =
                "Mod updates found ({0}). RCON is not configured; auto-restart will wait until RCON is set up.",
            ["mods.manualCheck"] = "Manual Workshop mod update check…",
            ["mods.scheduledCheck"] = "Scheduled Workshop mod update check…",
            ["mods.workshopUpdatesDetected"] = "Workshop updates detected: {0}",
            ["mods.restartAbortedNoBat"] = "Mod-update restart aborted: start file not found.",
            ["mods.restartAbortedInProgress"] = "Mod-update restart aborted: another restart is in progress.",
            ["mods.pendingRestartCancelled"] = "Mod-update pending restart cancelled.",
            ["mods.noPendingRestart"] = "No cancellable mod-update restart pending.",
            ["mods.autoRestartFailed"] =
                "Mod update was detected but automatic restart failed and needs manual attention: {0}",
            ["mods.autoRestartFailedDiscord"] =
                "🔔 **Game Server** – Mod update restart failed: {0}",

            // Mod Manager: add Workshop mod
            ["modAdd.busy"] = "Another mod check is already running.",
            ["modAdd.invalidId"] = "Enter a numeric Workshop ID or a Steam Workshop URL.",
            ["modAdd.noIni"] = "Load a server.ini in Config first.",
            ["modAdd.failed"] = "Mod Manager error: {0}",
            ["modAdd.steamCmdMissing"] =
                "SteamCMD is not installed. Download it in Settings or use the Download SteamCMD button.",
            ["modAdd.stopForDownload"] =
                "The server is running, so SteamCMD was not started. Stop the server to download missing metadata.",
            ["modAdd.downloadDone"] = "Workshop item downloaded.",
            ["modAdd.downloadCancelled"] = "Workshop download cancelled.",
            ["modAdd.downloadFailed"] = "Workshop download failed: {0}",
            ["modAdd.downloadStillRunning"] =
                "SteamCMD did not stop. Close it manually before starting the server or adding another mod.",
            ["modAdd.steamSuggestionWarning"] =
                "Mod IDs were read from the Steam description. Verify them before applying.",
            ["modAdd.needsManualModIds"] = "No Mod IDs were found. Enter them manually.",
            ["modAdd.scanWarnings"] =
                "Some installed mod metadata could not be read. See the log for details.",
            ["mods.selectWorkshopFolder"] =
                "Select the server's Workshop content folder (steamapps\\workshop\\content\\108600 or workshop\\content\\108600), or its parent folder.",
            ["mods.workshopFolderInvalid"] =
                "The selected Workshop folder does not exist.",
            ["mod.searchingWorkshopFolder"] =
                "Searching the local drives for the server's Workshop content folder…",
            ["mod.workshopFolderNotFound"] =
                "The server's Workshop content folder was not found automatically. Use Locate Workshop folder once.",
            ["modAdd.blockedMaintenance"] =
                "A server operation is in progress. Wait for it to finish.",
            ["modAdd.blockedServerRunning"] =
                "Stop the server before downloading or writing server.ini.",
            ["modAdd.stopUnverified"] =
                "Could not verify that the server is stopped. Check the server process and try again.",
            ["modAdd.previewExpired"] =
                "The preview is no longer valid because the server.ini or its target changed. Check the mod again.",
            ["modAdd.saved"] = "Mod added to server.ini.",
            ["modAdd.alreadyConfigured"] =
                "The Workshop item and its Mod IDs were already configured.",

            // Scheduler
            ["scheduler.started"] = "Scheduler started.",
            ["scheduler.stopped"] = "Scheduler stopped.",
            ["scheduler.restartHour"] = "Restart triggered for hour {0}:00.",
            ["scheduler.preAnnounce"] = "Pre-restart announcement ({0} min) for upcoming restart at {1}:00.",
            ["scheduler.scheduledRestart"] = "Scheduled restart triggered (hour {0}:00).",
            ["scheduler.preAnnounceResponse"] = "Pre-restart announcement ({0} min) response: {1}",
            ["scheduler.preAnnounceFailed"] = "Pre-restart announcement ({0} min) failed: {1}",

            // Restart routine
            ["restart.routineStarted"] = "Restart routine started.",
            ["restart.startFile"] = "Start file: {0}",
            ["restart.waiting55"] = "Waiting 55 seconds...",
            ["restart.waiting5"] = "Waiting 5 seconds...",
            ["restart.javaKill"] = "Fallback: Project Zomboid Java still running — forcing KillServerTree.",
            ["restart.cleanShutdown"] = "No Project Zomboid Java left — clean shutdown succeeded.",
            ["restart.startingServer"] = "Starting server: {0}",
            ["restart.serverStarted"] = "Server started (PID {0}).",
            ["restart.error"] = "Error in restart routine: {0}",
            ["restart.inProgress"] = "Restart already in progress.",
            ["restart.cannotSchedule"] = "Cannot schedule: a restart is already in progress.",
            ["restart.skipped"] = "Restart skipped — server already offline.",
            ["restart.startAborted"] = "Server start aborted: start file not found at {0}",
            ["restart.routineFinished"] = "Restart routine finished.",
            ["restart.modUpdateCheckSkipped"] = "Mod update check skipped: {0}",
            ["restart.discordModUpdateNote"] = "Discord mod update note: {0}",
            ["restart.skippedInProgress"] = "Restart skipped (a restart is already in progress).",
            ["restart.waitingCleanShutdown"] = "Waiting 15 seconds for a clean shutdown...",
            ["restart.warningRconUnavailable"] = "RCON is unavailable ({0}) — skipping the 1-minute warning.",
            ["restart.quitRconFailed"] = "RCON quit failed ({0}) — waiting for shutdown before force-stop.",
            ["restart.saveFailedAbort"] = "RCON save failed ({0}) — restart aborted to avoid data loss.",
            ["restart.stopUnverified"] = "Could not verify that the server stopped — restart aborted to avoid two servers.",
            ["server.rconRequiredRestart"] = "RCON is not configured. Restart is blocked to avoid data loss; type save and quit in the server console.",
            ["server.rconRequiredStop"] = "RCON is not configured. Stop is blocked to avoid data loss; type save and quit in the server console.",
            ["server.rconStopFailed"] = "RCON quit failed ({0}); the server was not force-stopped to avoid data loss.",
            ["server.rconSaveFailed"] = "RCON save failed ({0}); stop aborted to avoid data loss.",
            ["server.stopUnverified"] = "The server could not be verified as stopped; it may still be running.",
            ["restart.warning10"] = "Server is restarting in 10 minutes, please find a safe place!",
            ["restart.warning5"] = "Server is restarting in 5 minutes, better stop fighting!",
            ["restart.warning1"] = "Server restart in 1 minute!",
            ["restart.warningOther"] = "Server restarting in {0} minutes!",

            ["config.brokenTitle"] = "Settings file damaged",
            ["config.brokenBody"] =
                "Your config.json could not be read and was reset to defaults.\n\nBackup:\n{0}\n\nPlease re-check Settings (paths, RCON, Discord, schedules).",
            ["config.brokenNoBackup"] = "(backup could not be created)",
            ["config.brokenDetail"] = "Details: {0}",
            ["config.brokenLog"] = "WARNING: config.json was damaged — reset to defaults. Backup: {0}",

            ["close.title"] = "Zomboid Manager",
            ["close.heading"] = "Server is still running",
            ["close.body"] =
                "The Project Zomboid server appears to be running. What should happen when you close the manager?",
            ["close.stopAndClose"] = "Stop server & close",
            ["close.leaveRunning"] = "Leave running in background",
            ["close.updateInProgress"] =
                "A SteamCMD update is running. Wait for it to finish before closing Zomboid Manager.",
            ["close.steamCmdInstallInProgress"] =
                "SteamCMD is being installed. Wait for it to finish before closing Zomboid Manager.",
            ["close.steamCmdInstallCancelPrompt"] =
                "SteamCMD is being installed. Cancel the installation and close Zomboid Manager?",
            ["close.maintenanceInProgress"] =
                "A server operation is in progress. Wait for it to finish before closing Zomboid Manager.",

            // App self-update
            ["appUpdate.inProgress"] = "An update is already in progress.",
            ["appUpdate.checking"] = "Checking for updates…",
            ["appUpdate.downloading"] = "Updating to {0}…",
            ["appUpdate.downloadingProgress"] = "Updating to {0}… {1}%",
            ["appUpdate.restarting"] = "Restarting into {0}…",
            ["appUpdate.failed"] = "Update failed: {0}",
            ["appUpdate.couldNotOpenLink"] = "Could not open link: {0}",
            ["appUpdate.startupTitle"] = "Update Available",
            ["appUpdate.startupPrompt"] = "A new update is available ({0}). Do you want to update now?",

            // Discord
            ["discord.workshopReadFailed"] = "Could not read Workshop IDs from ini: {0}",
            ["discord.notifyFailed"] = "Discord notify failed: {0}",
            ["discord.notifyError"] = "Discord notify error: {0}",
            ["discord.hourlyPosted"] = "Discord custom hourly event posted ({0}:00).",
            ["discord.testMessage"] = "🔔 Zomboid Manager test message — webhook is working.",

            // Players / whitelist
            ["player.invalidAction"] = "Invalid player action or missing fields.",

            // Log analyzer
            ["logs.noLogLoaded"] = "No log loaded.",
            ["logs.pathOutside"] = "Path is outside configured log folders.",
            ["logs.adminCommandsMissing"] = "admin_commands.json not found.",
            ["logs.adminCommandsInvalid"] = "admin_commands.json has no commands array.",

            // Stats
            ["stats.hardwareFailed"] = "Hardware stats failed: {0}",

            // Manual mod mapping
            ["modMapping.notInList"] =
                "Mod ID '{0}' is mapped to Workshop {1} but is not in the configured Mods= list.",

            // Server process manager (forwarded)
            ["process.batLaunched"] = "Server .bat launched in a separate console window.",
            ["process.batFile"] = "File: {0}",
            ["process.noJava"] = "No running Java processes found.",
            ["process.terminatedJava"] = "Terminated Java process (PID {0})",
            ["process.closedConsole"] = "Closed leftover console (PID {0})",
            ["process.embeddedPid"] = "Started embedded process PID {0}",
        }.ToFrozenDictionary();

    private static FrozenDictionary<string, string> BuildDe() =>
        new Dictionary<string, string>
        {
            ["steamcmd.downloadOffer"] = "Für diese Aktion wird SteamCMD benötigt. Jetzt herunterladen?",
            ["steamcmd.downloading"] = "SteamCMD wird heruntergeladen… {0}%",
            ["steamcmd.extracting"] = "SteamCMD wird entpackt…",
            ["steamcmd.bootstrapping"] = "SteamCMD wird initialisiert (erster Start)…",
            ["steamcmd.selfUpdate"] = "SteamCMD aktualisiert sich selbst…",
            ["steamcmd.installed"] = "SteamCMD ist bereit.",
            ["steamcmd.installFailed"] = "SteamCMD-Installation fehlgeschlagen: {0}",
            ["steamcmd.downloadBusy"] = "Ein SteamCMD-Download läuft bereits.",
            ["steamcmd.installBlocked"] =
                "SteamCMD kann nicht installiert werden, solange ein Server-Update, ein Workshop-Download oder eine Server-Aktion läuft.",
            ["steamcmd.installCancelled"] = "SteamCMD-Installation abgebrochen.",
            ["steamcmd.searching"] = "SteamCMD wird gesucht…",
            ["steamcmd.notInstalled"] = "SteamCMD ist nicht installiert. In den Einstellungen unter Pfade herunterladen.",
            ["steamcmd.alreadyRunning"] = "Ein Server-Update läuft bereits.",
            ["steamcmd.blockedByMaintenance"] =
                "Update nicht möglich, während Start, Stopp oder Neustart läuft.",
            ["steamcmd.confirm"] =
                "Prüfung und Update auf dem neuesten B42-Stable-Branch. Bei Bedarf wird der Server gestoppt. Fortfahren?",
            ["steamcmd.checking"] = "Prüfe B42 Stable Update…",
            ["steamcmd.serverPathMissing"] = "Server-Pfad nicht konfiguriert.",
            ["steamcmd.stoppingServer"] = "Server wird für das Update gestoppt…",
            ["steamcmd.stopFailed"] = "Server konnte nicht sicher gestoppt werden; Update abgebrochen.",
            ["close.stopFailed"] = "Stop & Close fehlgeschlagen: {0}",
            ["steamcmd.stopUnverified"] = "Server-Stopp konnte nicht bestätigt werden; Update abgebrochen.",
            ["steamcmd.running"] = "SteamCMD Update läuft…",
            ["steamcmd.couldNotStart"] = "SteamCMD konnte nicht gestartet werden.",
            ["steamcmd.finished"] = "B42 Stable Update abgeschlossen.",
            ["steamcmd.finishedStartServer"] = " Starte den Server einmal, um die Version im Log zu prüfen.",
            ["steamcmd.finishedVersion"] = " Version: {0}.",
            ["steamcmd.errorCode"] = "SteamCMD Fehler (Code {0}).",
            ["steamcmd.failed"] = "Update fehlgeschlagen: {0}",
            ["steamcmd.toastUpToDate"] = "Server ist bereits auf dem neuesten Stand.",
            ["steamcmd.toastSuccess"] = "Server erfolgreich aktualisiert!",
            ["steamcmd.statusInProgress"] = "Update läuft…",
            ["steamcmd.statusChecking"] = "Update-Prüfung…",
            ["steamcmd.statusStopping"] = "Server wird gestoppt…",
            ["steamcmd.statusRunning"] = "SteamCMD Update läuft…",
            ["steamcmd.checkUnclear"] = "Update-Status unklar — Update wird ausgeführt.",
            ["steamcmd.upToDate"] =
                "B42 Stable ist aktuell (Steam: bereits installiert). Starte den Server einmal, um die Version im Log zu sehen.",
            ["steamcmd.upToDateVersion"] = "B42 Stable ist aktuell (Version {0}).",
            ["steamcmd.updateStarting"] = "B42 Stable Update wird gestartet (Version {0})…",
            ["steamcmd.updateStartingNoVersion"] = "B42 Stable Update wird gestartet…",
            ["steamcmd.branchMismatch"] = "Installierter Branch ist beta {0}, Ziel ist {1}.",
            ["steamcmd.branch.b42Stable"] = "B42 Stable",
            ["steamcmd.branch.build41"] = "Build 41",
            ["steamcmd.branch.b42Unstable"] = "B42 Unstable (42.19)",
            ["steamcmd.branch.beta"] = "beta {0}",

            ["settings.saved"] = "Einstellungen gespeichert.",
            ["settings.zomboidAutoDetected"] = "Auto: {0} (aus {1})",
            ["settings.zomboidAutoPending"] = "Auto: {0} (aus {1}; Ordner noch nicht erstellt)",
            ["settings.zomboidAutoNotFound"] = "Auto: Daten-Ordner noch nicht erkannt.",
            ["settings.zomboidExplicitMissing"] = "Konfigurierter Daten-Ordner ist nicht verfügbar: {0}",
            ["settings.zomboidExplicitMissingSuggestion"] =
                "Konfigurierter Daten-Ordner ist nicht verfügbar: {0}. Erkannt: {1} ({2})",
            ["settings.zomboidInstallFolder"] =
                "Der konfigurierte Ordner sieht wie der Server-Installationsordner aus. Erkannter Daten-Ordner: {0} ({1})",
            ["settings.zomboidInstallFolderNoSuggestion"] =
                "Der konfigurierte Ordner sieht wie der Server-Installationsordner aus; kein Daten-Ordner automatisch erkannt.",
            ["settings.zomboidAmbiguousAuto"] =
                "Mehrere mögliche Daten-Ordner gefunden. Bitte den richtigen über Durchsuchen auswählen.",
            ["settings.zomboidAutoEnabled"] = "Zomboid Daten-Ordner: automatische Erkennung aktiviert.",
            ["settings.steamCmdPathSaved"] = "SteamCMD-Pfad gespeichert: {0}",
            ["settings.steamCmdPathSaveFailed"] = "SteamCMD-Pfad konnte nicht gespeichert werden: {0}",
            ["settings.zomboidManualOverride"] =
                "Manueller Daten-Ordner. Auto erkennt ihn aus dem Server-Ordner.",
            ["settings.zomboidMatchesAuto"] =
                "Dieser Ordner entspricht dem automatisch erkannten Daten-Ordner.",
            ["settings.zomboidSource.actualCachedir"] = "Server-Kommandozeile",
            ["settings.zomboidSource.startBat"] = "Start-BAT",
            ["settings.zomboidSource.explicit"] = "manuelle Auswahl",
            ["settings.zomboidSource.userPath"] = "Zomboid-Benutzerpfad",
            ["settings.zomboidSource.ini"] = "geladene INI",
            ["settings.zomboidSource.portable"] = "Server-Ordner",
            ["settings.zomboidSource.sibling"] = "benachbarter Zomboid-Ordner",
            ["settings.zomboidSource.userProfile"] = "Benutzerprofil",
            ["settings.zomboidSource.none"] = "unbekannt",
            ["hours.saved"] = "Stunden gespeichert: {0}",
            ["hours.none"] = "(keine)",

            ["server.alreadyOnline"] =
                "Server scheint bereits online (Java-Prozess erkannt). Zuerst Stop, dann Start.",
            ["server.starting"] = "Starte: {0}",
            ["server.consoleOpened"] = "Server-Konsole geöffnet (PID {0}).",
            ["server.startFailed"] = "Start fehlgeschlagen: {0}",
            ["server.stoppingRcon"] = "Stoppe per RCON quit...",
            ["server.stopCompleted"] = "Stop abgeschlossen.",
            ["server.startBatMissing"] =
                "Start-Datei nicht gefunden. Server-Ordner + Start-.bat in Einstellungen konfigurieren.",
            ["server.alreadyOnlineShort"] = "Server bereits online. Zuerst Stop, dann Start.",
            ["server.startRequested"] = "Server-Start angefordert — Konsolenfenster sollte sich öffnen.",
            ["server.startedMarkerTimeout"] =
                "Timeout beim Warten auf *** SERVER STARTED *** (20 Min.) — Server-Start möglicherweise fehlgeschlagen.",
            ["server.startedMarkerWatchFailed"] = "Server-Start-Überwachung fehlgeschlagen: {0}",
            ["server.readinessUnverified"] =
                "Server-Bereitschaft nicht bestätigt. Geprüfte Logs: {0}",
            ["server.readinessUnverifiedNoLogs"] =
                "Server-Bereitschaft nicht bestätigt; keine Logdateien gefunden.",
            ["server.processExited"] = "[Server-Prozess beendet]",
            ["server.consoleExited"] = "[Server-Konsole geschlossen; Java-Prozess läuft weiter]",
            ["server.noRestartYet"] = "Noch kein Neustart in dieser Sitzung",

            ["rcon.noResponse"] = "Keine Antwort vom Server.",
            ["rcon.connectionOk"] = "Verbindung erfolgreich",
            ["rcon.noCommand"] = "Kein Befehl eingegeben.",
            ["rcon.emptyResponse"] = "(leere Antwort)",
            ["rcon.noRconResponse"] = "Keine RCON-Antwort.",
            ["rcon.prefix"] = "RCON: {0}",
            ["rcon.response"] = "RCON-Antwort: {0}",

            ["config.noIniLoaded"] =
                "Keine INI geladen. Bitte zuerst im Config-Tab eine server.ini laden.",
            ["config.iniSaved"] = "Konfiguration gespeichert!",
            ["config.iniChangedOnDisk"] =
                "server.ini wurde außerhalb des Editors geändert (z. B. durch den Mod-Manager). Es wurde nichts gespeichert. Lade die Datei neu und übernimm deine Änderungen erneut.",
            ["config.error"] = "Fehler: {0}",
            ["config.dialogError"] = "Dialogfehler: {0}",
            ["config.sandboxSaved"] = "SandboxVars gespeichert.",
            ["config.sandboxNotFound"] =
                "SandboxVars.lua nicht gefunden. Zomboid-Datenpfad setzen und server.ini laden.",
            ["config.profileSaved"] = "Profil '{0}' gespeichert.",
            ["config.profileApplied"] = "Profil '{0}' angewendet.",
            ["config.profileRenamed"] = "Profil umbenannt in '{0}'.",
            ["config.profileDeleted"] = "Profil gelöscht.",
            ["config.noBatFound"] = "Keine .bat-Dateien gefunden — Start-Datei bitte manuell wählen.",
            ["config.startBatAuto"] = "Start-Datei automatisch erkannt: {0}",
            ["config.multipleBat"] = "Mehrere .bat-Dateien gefunden — Start-Datei bitte manuell wählen.",

            ["dialog.sandboxVars"] = "SandboxVars.lua auswählen",
            ["dialog.serverIni"] = "Project Zomboid Server-Konfiguration auswählen",
            ["dialog.serverFolder"] =
                "Project Zomboid Server-Ordner auswählen (Ordner mit StartServer64.bat)",
            ["dialog.zomboidData"] =
                "Zomboid Daten-Ordner auswählen (Ordner mit 'Server' Unterordner, z. B. …\\Zomboid)",
            ["dialog.logFile"] = "Log-Datei öffnen",
            ["dialog.startBat"] = "Server-Start-.bat auswählen",
            ["dialog.luaFiles"] = "Lua-Dateien",
            ["dialog.iniFiles"] = "INI-Dateien",
            ["dialog.batFiles"] = "Batch-Dateien",
            ["dialog.logFiles"] = "Log-Dateien",
            ["dialog.allFiles"] = "Alle Dateien",

            ["backup.cancelRequested"] = "Backup-Abbruch angefordert.",
            ["backup.scheduleSaved"] = "Backup-Plan gespeichert.",
            ["backup.alreadyRunning"] = "Ein Backup läuft bereits.",
            ["backup.scheduledTriggered"] = "Geplantes Backup gestartet.",
            ["backup.oneTimeDisabled"] = "Einmal-Backup-Plan nach Ausführung deaktiviert.",
            ["backup.completed"] = "Geplantes Backup abgeschlossen: {0}",
            ["backup.resultCreated"] = "Backup erstellt ({0} Dateien → {1}).",
            ["backup.cancelled"] = "Geplantes Backup abgebrochen.",
            ["backup.cancelledMessage"] = "Backup abgebrochen.",
            ["backup.failed"] = "Geplantes Backup fehlgeschlagen: {0}",

            ["broadcast.saved"] = "Broadcast-Nachrichten gespeichert.",
            ["broadcast.invalidSlot"] = "Ungültiger Broadcast-Slot.",
            ["broadcast.emptyMessage"] = "Nachrichtentext ist leer.",
            ["broadcast.serverOffline"] = "Server offline — Nachricht nicht gesendet.",
            ["broadcast.sentNow"] = "Slot {0} jetzt gesendet.",
            ["broadcast.rconFailed"] = "RCON-Senden fehlgeschlagen.",
            ["broadcast.logSendNowCommand"] = "Broadcast-Slot {0} sofort senden: {1}",
            ["broadcast.logSentNowUnchanged"] = "Broadcast-Slot {0} jetzt gesendet (Plan unverändert).",
            ["broadcast.logSendNowFailed"] = "Broadcast-Slot {0} sofort senden fehlgeschlagen: {1}",
            ["broadcast.logSkippedOffline"] = "Broadcast-Slot {0} übersprungen (Server offline).",
            ["broadcast.logFailedRcon"] = "Broadcast-Slot {0} fehlgeschlagen (RCON): {1}",
            ["broadcast.logSent"] = "Broadcast-Slot {0} gesendet.",
            ["broadcast.logFailed"] = "Broadcast-Slot {0} fehlgeschlagen: {1}",

            ["mods.autoRestartSaved"] = "Mod-Update-Auto-Restart Einstellungen gespeichert.",
            ["mods.noWorkshopIds"] =
                "Keine Workshop-IDs konfiguriert (zuerst server.ini im Config-Tab laden).",
            ["mods.noUpdates"] = "Keine Mod-Updates gefunden.",
            ["mods.updated"] = "Mods aktualisiert: {0}",
            ["mods.checkFailed"] = "Mod-Update-Prüfung fehlgeschlagen: {0}",
            ["mods.restartDeferredMaintenance"] =
                "Mod-Updates gefunden ({0}). Der Neustart bleibt ausstehend, bis der Server gestartet oder neu gestartet wird.",
            ["mods.restartDeferredOffline"] =
                "Mod-Updates gefunden ({0}). Der Server ist offline; der Neustart wartet, bis der Server gestartet wird.",
            ["mods.restartDeferredRcon"] =
                "Mod-Updates gefunden ({0}). RCON ist nicht konfiguriert; der Auto-Neustart wartet, bis RCON eingerichtet ist.",
            ["mods.manualCheck"] = "Manuelle Workshop-Mod-Update-Prüfung…",
            ["mods.scheduledCheck"] = "Geplante Workshop-Mod-Update-Prüfung…",
            ["mods.workshopUpdatesDetected"] = "Workshop-Updates erkannt: {0}",
            ["mods.restartAbortedNoBat"] = "Mod-Update-Restart abgebrochen: Start-Datei nicht gefunden.",
            ["mods.restartAbortedInProgress"] = "Mod-Update-Restart abgebrochen: ein anderer Restart läuft bereits.",
            ["mods.pendingRestartCancelled"] = "Ausstehender Mod-Update-Restart abgebrochen.",
            ["mods.noPendingRestart"] = "Kein abbrechbarer Mod-Update-Restart ausstehend.",
            ["mods.autoRestartFailed"] =
                "Mod-Update erkannt, aber automatischer Restart fehlgeschlagen — manuelle Prüfung nötig: {0}",
            ["mods.autoRestartFailedDiscord"] =
                "🔔 **Game Server** – Mod-Update-Restart fehlgeschlagen: {0}",

            ["modAdd.busy"] = "Es läuft bereits eine Mod-Prüfung.",
            ["modAdd.invalidId"] = "Numerische Workshop-ID oder Steam-Workshop-URL eingeben.",
            ["modAdd.noIni"] = "Zuerst eine server.ini im Config-Tab laden.",
            ["modAdd.failed"] = "Mod-Manager-Fehler: {0}",
            ["modAdd.steamCmdMissing"] =
                "SteamCMD ist nicht installiert. In den Einstellungen oder über die Schaltfläche SteamCMD herunterladen installieren.",
            ["modAdd.stopForDownload"] =
                "Der Server läuft, daher wurde SteamCMD nicht gestartet. Server stoppen, um fehlende Metadaten zu laden.",
            ["modAdd.downloadDone"] = "Workshop-Item heruntergeladen.",
            ["modAdd.downloadCancelled"] = "Workshop-Download abgebrochen.",
            ["modAdd.downloadFailed"] = "Workshop-Download fehlgeschlagen: {0}",
            ["modAdd.downloadStillRunning"] =
                "SteamCMD wurde nicht beendet. Vor dem Serverstart oder dem nächsten Mod bitte manuell schließen.",
            ["modAdd.steamSuggestionWarning"] =
                "Mod-IDs wurden aus der Steam-Beschreibung gelesen. Vor dem Übernehmen prüfen.",
            ["modAdd.needsManualModIds"] = "Keine Mod-IDs gefunden. Bitte manuell eingeben.",
            ["modAdd.scanWarnings"] =
                "Einige Mod-Metadaten konnten nicht gelesen werden. Details im Log.",
            ["mods.selectWorkshopFolder"] =
                "Den Workshop-Ordner des Servers auswählen (steamapps\\workshop\\content\\108600 oder workshop\\content\\108600) oder dessen übergeordneten Ordner.",
            ["mods.workshopFolderInvalid"] =
                "Der ausgewählte Workshop-Ordner existiert nicht.",
            ["mod.searchingWorkshopFolder"] =
                "Lokale Laufwerke werden nach dem Workshop-Ordner des Servers durchsucht…",
            ["mod.workshopFolderNotFound"] =
                "Der Workshop-Ordner des Servers wurde nicht automatisch gefunden. Einmal „Workshop-Ordner auswählen“ verwenden.",
            ["modAdd.blockedMaintenance"] = "Eine Server-Operation läuft. Bitte abwarten.",
            ["modAdd.blockedServerRunning"] =
                "Server stoppen, bevor heruntergeladen oder server.ini geschrieben wird.",
            ["modAdd.stopUnverified"] =
                "Der Serverstatus konnte nicht geprüft werden. Serverprozess kontrollieren und erneut versuchen.",
            ["modAdd.previewExpired"] =
                "Die Vorschau ist nicht mehr gültig, weil sich server.ini oder das Ziel geändert hat. Mod erneut prüfen.",
            ["modAdd.saved"] = "Mod wurde in server.ini eingetragen.",
            ["modAdd.alreadyConfigured"] =
                "Workshop-Item und Mod-IDs waren bereits eingetragen.",

            ["scheduler.started"] = "Scheduler gestartet.",
            ["scheduler.stopped"] = "Scheduler gestoppt.",
            ["scheduler.restartHour"] = "Restart für Stunde {0}:00 ausgelöst.",
            ["scheduler.preAnnounce"] = "Vorab-Ankündigung ({0} Min.) für Restart um {1}:00.",
            ["scheduler.scheduledRestart"] = "Geplanter Restart ausgelöst (Stunde {0}:00).",
            ["scheduler.preAnnounceResponse"] = "Vorab-Ankündigung ({0} Min.) Antwort: {1}",
            ["scheduler.preAnnounceFailed"] = "Vorab-Ankündigung ({0} Min.) fehlgeschlagen: {1}",

            ["restart.routineStarted"] = "Restart-Routine gestartet.",
            ["restart.startFile"] = "Start-Datei: {0}",
            ["restart.waiting55"] = "Warte 55 Sekunden...",
            ["restart.waiting5"] = "Warte 5 Sekunden...",
            ["restart.javaKill"] = "Fallback: Project-Zomboid-Java läuft noch — erzwinge KillServerTree.",
            ["restart.cleanShutdown"] = "Kein Project-Zomboid-Java mehr — sauberer Shutdown.",
            ["restart.startingServer"] = "Starte Server: {0}",
            ["restart.serverStarted"] = "Server gestartet (PID {0}).",
            ["restart.error"] = "Fehler in Restart-Routine: {0}",
            ["restart.inProgress"] = "Restart läuft bereits.",
            ["restart.cannotSchedule"] = "Nicht planbar: Restart läuft bereits.",
            ["restart.skipped"] = "Restart übersprungen — Server bereits offline.",
            ["restart.startAborted"] = "Server-Start abgebrochen: Start-Datei nicht gefunden unter {0}",
            ["restart.routineFinished"] = "Restart-Routine abgeschlossen.",
            ["restart.modUpdateCheckSkipped"] = "Mod-Update-Prüfung übersprungen: {0}",
            ["restart.discordModUpdateNote"] = "Discord Mod-Update-Hinweis: {0}",
            ["restart.skippedInProgress"] = "Restart übersprungen (ein Restart läuft bereits).",
            ["restart.waitingCleanShutdown"] = "Warte 15 Sekunden auf sauberen Shutdown...",
            ["restart.warningRconUnavailable"] = "RCON ist nicht erreichbar ({0}) — 1-Minuten-Warnung wird übersprungen.",
            ["restart.quitRconFailed"] = "RCON-Quit fehlgeschlagen ({0}) — warte auf Shutdown, dann Force-Stop.",
            ["restart.saveFailedAbort"] = "RCON-Speichern fehlgeschlagen ({0}) — Restart abgebrochen, um Datenverlust zu vermeiden.",
            ["restart.stopUnverified"] = "Server-Stopp konnte nicht bestätigt werden — Restart abgebrochen, um zwei Server zu vermeiden.",
            ["server.rconRequiredRestart"] = "RCON ist nicht konfiguriert. Restart ist zum Schutz vor Datenverlust blockiert; tippe save und quit in der Serverkonsole.",
            ["server.rconRequiredStop"] = "RCON ist nicht konfiguriert. Stop ist zum Schutz vor Datenverlust blockiert; tippe save und quit in der Serverkonsole.",
            ["server.rconStopFailed"] = "RCON-Quit fehlgeschlagen ({0}); der Server wurde zum Schutz vor Datenverlust nicht erzwungen beendet.",
            ["server.rconSaveFailed"] = "RCON-Speichern fehlgeschlagen ({0}); Stop abgebrochen, um Datenverlust zu vermeiden.",
            ["server.stopUnverified"] = "Der Server-Stopp konnte nicht bestätigt werden; er läuft möglicherweise noch.",
            ["restart.warning10"] = "Server startet in 10 Minuten neu, suche dir einen sicheren Ort!",
            ["restart.warning5"] = "Server startet in 5 Minuten neu, beende den Kampf!",
            ["restart.warning1"] = "Serverneustart in einer Minute!",
            ["restart.warningOther"] = "Server startet in {0} Minuten neu!",

            ["config.brokenTitle"] = "Einstellungsdatei beschädigt",
            ["config.brokenBody"] =
                "config.json konnte nicht gelesen werden und wurde auf Standardwerte zurückgesetzt.\n\nBackup:\n{0}\n\nBitte prüfe die Einstellungen (Pfade, RCON, Discord, Zeitpläne).",
            ["config.brokenNoBackup"] = "(Backup konnte nicht erstellt werden)",
            ["config.brokenDetail"] = "Details: {0}",
            ["config.brokenLog"] = "WARNUNG: config.json war beschädigt — auf Standardwerte zurückgesetzt. Backup: {0}",

            ["close.title"] = "Zomboid Manager",
            ["close.heading"] = "Server läuft noch",
            ["close.body"] =
                "Der Project-Zomboid-Server scheint noch zu laufen. Was soll beim Schließen des Managers passieren?",
            ["close.stopAndClose"] = "Server stoppen & schließen",
            ["close.leaveRunning"] = "Im Hintergrund weiterlaufen lassen",
            ["close.updateInProgress"] =
                "Ein SteamCMD-Update läuft. Warte, bis es abgeschlossen ist, bevor Zomboid Manager geschlossen wird.",
            ["close.steamCmdInstallInProgress"] =
                "SteamCMD wird installiert. Warte, bis die Installation abgeschlossen ist, bevor Zomboid Manager geschlossen wird.",
            ["close.steamCmdInstallCancelPrompt"] =
                "SteamCMD wird installiert. Installation abbrechen und Zomboid Manager schließen?",
            ["close.maintenanceInProgress"] =
                "Eine Server-Aktion läuft. Bitte warte, bis sie abgeschlossen ist, bevor du Zomboid Manager schließt.",

            ["appUpdate.inProgress"] = "Ein Update läuft bereits.",
            ["appUpdate.checking"] = "Suche Updates…",
            ["appUpdate.downloading"] = "Update auf {0}…",
            ["appUpdate.downloadingProgress"] = "Update auf {0}… {1}%",
            ["appUpdate.restarting"] = "Neustart in {0}…",
            ["appUpdate.failed"] = "Update fehlgeschlagen: {0}",
            ["appUpdate.couldNotOpenLink"] = "Link konnte nicht geöffnet werden: {0}",
            ["appUpdate.startupTitle"] = "Update verfügbar",
            ["appUpdate.startupPrompt"] = "Ein neues Update ist verfügbar ({0}). Möchtest du jetzt aktualisieren?",

            ["discord.workshopReadFailed"] = "Workshop-IDs aus INI konnten nicht gelesen werden: {0}",
            ["discord.notifyFailed"] = "Discord-Benachrichtigung fehlgeschlagen: {0}",
            ["discord.notifyError"] = "Fehler bei der Discord-Benachrichtigung: {0}",
            ["discord.hourlyPosted"] = "Discord Stunden-Event gepostet ({0}:00).",
            ["discord.testMessage"] = "🔔 Zomboid Manager Test — Webhook funktioniert.",

            ["player.invalidAction"] = "Ungültige Spieler-Aktion oder fehlende Felder.",

            ["logs.noLogLoaded"] = "Kein Log geladen.",
            ["logs.pathOutside"] = "Pfad liegt außerhalb der konfigurierten Log-Ordner.",
            ["logs.adminCommandsMissing"] = "admin_commands.json nicht gefunden.",
            ["logs.adminCommandsInvalid"] = "admin_commands.json enthält kein Array namens commands.",

            ["stats.hardwareFailed"] = "Hardware-Statistik fehlgeschlagen: {0}",

            ["modMapping.notInList"] =
                "Mod-ID '{0}' ist der Workshop-ID {1} zugeordnet, aber nicht in der Mods=-Liste.",

            ["process.batLaunched"] = "Server-.bat in separatem Konsolenfenster gestartet.",
            ["process.batFile"] = "Datei: {0}",
            ["process.noJava"] = "Keine laufenden Java-Prozesse gefunden.",
            ["process.terminatedJava"] = "Java-Prozess beendet (PID {0})",
            ["process.closedConsole"] = "Übriges Konsolenfenster geschlossen (PID {0})",
            ["process.embeddedPid"] = "Eingebetteter Prozess gestartet PID {0}",
        }.ToFrozenDictionary();
}
