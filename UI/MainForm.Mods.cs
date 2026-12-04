using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ZomboidManager;

public partial class MainForm
{
    private void HandleGetModList()
    {
        try
        {
            string? path = _config.LastIniFilePath;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                SendToWeb("mod_list_data", new
                {
                    success = false,
                    message = Ui("config.noIniLoaded"),
                    mods = Array.Empty<object>()
                });
                return;
            }

            Dictionary<string, string> raw = IniManager.ReadIni(path);
            (List<string> workshopIds, List<string> modIds) = IniManager.ParseModLists(raw);
            List<ManualModMapping> mappings = ManualModMappingHelper.Normalize(_config.ManualModMappings);
            List<ModListDisplayItem> items = ManualModMappingHelper.BuildDisplayItems(workshopIds, modIds, mappings);

            SendToWeb("mod_list_data", new
            {
                success = true,
                path,
                workshopCount = workshopIds.Count,
                modCount = modIds.Count,
                mappings = mappings.Select(ManualModMappingHelper.ToUiPayload),
                mods = items.Select(ManualModMappingHelper.ToUiPayload)
            });
        }
        catch (Exception ex)
        {
            SendToWeb("mod_list_data", new
            {
                success = false,
                message = ex.Message,
                mods = Array.Empty<object>()
            });
        }
    }

    private List<string> GetConfiguredWorkshopIds()
    {
        try
        {
            string? path = _config.LastIniFilePath;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return new List<string>();

            Dictionary<string, string> raw = IniManager.ReadIni(path);
            return IniManager.ParseModLists(raw).WorkshopIds;
        }
        catch (Exception ex)
        {
            SendToWeb("log", Ui("discord.workshopReadFailed", ex.Message));
            return new List<string>();
        }
    }

    private List<string> GetConfiguredModIds()
    {
        try
        {
            string? path = _config.LastIniFilePath;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return new List<string>();

            Dictionary<string, string> raw = IniManager.ReadIni(path);
            return IniManager.ParseModLists(raw).ModIds;
        }
        catch
        {
            return new List<string>();
        }
    }

    private string FormatUpdatedModLabel(string workshopId, string? steamTitle) =>
        ManualModMappingHelper.FormatUpdateLabel(workshopId, steamTitle, _config.ManualModMappings);

    private object BuildModUpdateAutoRestartPayload()
    {
        ModUpdateAutoRestartConfig cfg = _config.ModUpdateAutoRestart ?? new ModUpdateAutoRestartConfig();
        return new
        {
            enabled = cfg.Enabled,
            warningMessage = cfg.WarningMessage
                ?? "A mod has been updated. The server will restart in {minutes} minutes to apply the update.",
            warnMinutesBefore = Math.Max(0, cfg.WarnMinutesBefore),
            waitForEmpty = cfg.WaitForEmpty,
            maxWaitMinutes = Math.Max(1, cfg.MaxWaitMinutes)
        };
    }

    private void WireModUpdateRestartEvents()
    {
        _modUpdateRestartFlow.StatusChanged += () =>
        {
            try
            {
                if (InvokeRequired)
                    BeginInvoke(PushModUpdateRestartStatus);
                else
                    PushModUpdateRestartStatus();
            }
            catch
            {
                // ignore UI push failures
            }
        };

        _modUpdateRestartFlow.Completed += (success, message, mods) =>
        {
            ModUpdateChecker.ModUpdateCheckResult? activeCheck = _activeModFlowDeferredCheck;
            if (ReferenceEquals(_activeModFlowDeferredCheck, activeCheck))
                _activeModFlowDeferredCheck = null;

            try
            {
                void Finish()
                {
                    PushModUpdateRestartStatus();

                    if (!success && string.Equals(message, "Cancelled.", StringComparison.Ordinal))
                    {
                        if (activeCheck is not null)
                        {
                            activeCheck.Commit(msg => SendToWeb("log", msg));
                            if (ReferenceEquals(_deferredModUpdateCheck, activeCheck))
                                _deferredModUpdateCheck = null;
                        }
                        _modUpdateFailureNotifier.Reset();
                        return;
                    }

                    if (!success)
                    {
                        if (activeCheck is not null
                            && ReferenceEquals(_deferredModUpdateCheck, activeCheck))
                        {
                            _deferredModUpdateRequiresNewLaunch = true;
                        }

                        string signature = message + "\n" + string.Join(", ", mods);
                        if (_modUpdateFailureNotifier.ShouldNotify(signature))
                        {
                            SendToWeb("log", Ui("mods.autoRestartFailed", message));
                            _ = NotifyDiscordAsync(
                                Ui("mods.autoRestartFailedDiscord", message)
                                + (mods.Count > 0 ? "\nMods: " + string.Join(", ", mods) : ""));
                        }
                        return;
                    }

                    _modUpdateFailureNotifier.Reset();
                }

                if (InvokeRequired)
                    BeginInvoke(Finish);
                else
                    Finish();
            }
            catch
            {
                // ignore
            }
        };
    }

    private void ApplyModUpdatePollTimer()
    {
        bool enabled = _config.ModUpdateAutoRestart?.Enabled == true;
        if (enabled)
        {
            if (!_modUpdatePollTimer.Enabled)
                _modUpdatePollTimer.Start();
        }
        else
        {
            _modUpdatePollTimer.Stop();
        }
    }

    private void PushModUpdateRestartStatus()
    {
        SendToWeb("mod_update_restart_status", _modUpdateRestartFlow.BuildStatusPayload());
    }

    private void HandleSaveModUpdateAutoRestart(JsonElement data)
    {
        ModUpdateAutoRestartConfig cfg = _config.ModUpdateAutoRestart ?? new ModUpdateAutoRestartConfig();

        bool GetBool(string name, bool fallback)
        {
            if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty(name, out JsonElement value))
                return fallback;
            return value.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.String => bool.TryParse(value.GetString(), out bool b) && b,
                _ => fallback
            };
        }

        int GetInt(string name, int fallback)
        {
            if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty(name, out JsonElement value))
                return fallback;
            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int n))
                return n;
            if (value.ValueKind == JsonValueKind.String && int.TryParse(value.GetString(), out int parsed))
                return parsed;
            return fallback;
        }

        string GetString(string name, string fallback)
        {
            if (data.ValueKind == JsonValueKind.Object
                && data.TryGetProperty(name, out JsonElement value)
                && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? fallback;
            }

            return fallback;
        }

        cfg.Enabled = GetBool("enabled", cfg.Enabled);
        cfg.WarningMessage = GetString("warningMessage", cfg.WarningMessage);
        if (string.IsNullOrWhiteSpace(cfg.WarningMessage))
        {
            cfg.WarningMessage =
                "A mod has been updated. The server will restart in {minutes} minutes to apply the update.";
        }

        cfg.WarnMinutesBefore = Math.Clamp(GetInt("warnMinutesBefore", cfg.WarnMinutesBefore), 0, 240);
        cfg.WaitForEmpty = GetBool("waitForEmpty", cfg.WaitForEmpty);
        cfg.MaxWaitMinutes = Math.Clamp(GetInt("maxWaitMinutes", cfg.MaxWaitMinutes), 1, 1440);

        _config.ModUpdateAutoRestart = cfg;
        ConfigManager.Save(_config);
        ApplyModUpdatePollTimer();
        SendToWeb("mod_update_auto_restart_saved", new { success = true });
        SendToWeb("log", Ui("mods.autoRestartSaved"));
        HandleGetSettings();
    }

    private void HandleSaveManualModMappings(JsonElement data)
    {
        var parsed = new List<ManualModMapping>();
        if (data.ValueKind == JsonValueKind.Object
            && data.TryGetProperty("mappings", out JsonElement listEl)
            && listEl.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in listEl.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                    continue;

                string workshopId = "";
                string displayName = "";
                var modIds = new List<string>();

                if (item.TryGetProperty("workshopId", out JsonElement ws)
                    && ws.ValueKind == JsonValueKind.String)
                {
                    workshopId = ws.GetString() ?? "";
                }

                if (item.TryGetProperty("displayName", out JsonElement nameEl)
                    && nameEl.ValueKind == JsonValueKind.String)
                {
                    displayName = nameEl.GetString() ?? "";
                }

                if (item.TryGetProperty("modIds", out JsonElement modsEl))
                {
                    if (modsEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (JsonElement modEl in modsEl.EnumerateArray())
                        {
                            if (modEl.ValueKind == JsonValueKind.String)
                            {
                                string? id = modEl.GetString();
                                if (!string.IsNullOrWhiteSpace(id))
                                    modIds.Add(id);
                            }
                        }
                    }
                    else if (modsEl.ValueKind == JsonValueKind.String)
                    {
                        string raw = modsEl.GetString() ?? "";
                        modIds.AddRange(raw.Split(new[] { ';', ',', '\n' },
                            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                    }
                }

                parsed.Add(new ManualModMapping
                {
                    WorkshopId = workshopId,
                    DisplayName = displayName,
                    ModIds = modIds
                });
            }
        }

        List<ManualModMapping> normalized = ManualModMappingHelper.Normalize(parsed);
        _config.ManualModMappings = normalized;
        ConfigManager.SaveImmediately(_config);

        List<string> warnings = ManualModMappingHelper.FindModIdsNotInConfiguredList(
                normalized,
                GetConfiguredModIds())
            .Select(warning => Ui("modMapping.notInList", warning.ModId, warning.WorkshopId))
            .ToList();

        foreach (string warning in warnings)
            SendToWeb("log", warning);

        SendToWeb("manual_mod_mappings_saved", new
        {
            success = true,
            mappings = normalized.Select(ManualModMappingHelper.ToUiPayload),
            warnings
        });
        HandleGetSettings();
        HandleGetModList();
    }

    private void HandleModUpdateCancelRestart()
    {
        if (_modUpdateRestartFlow.TryCancel())
        {
            SendToWeb("log", Ui("mods.pendingRestartCancelled"));
            PushModUpdateRestartStatus();
            _ = NotifyDiscordAsync(":orange_circle: Skipped scheduled restart");
        }
        else
        {
            SendToWeb("log", Ui("mods.noPendingRestart"));
            PushModUpdateRestartStatus();
        }
    }

    private async Task HandleModUpdateRestartNowAsync()
    {
        if (IsServerMaintenanceActive)
        {
            SendToWeb("log", ResolveMaintenanceBlockMessage("restart.inProgress"));
            PushModUpdateRestartStatus();
            return;
        }

        await StartModUpdateRestartFlowAsync(
            updatedMods: Array.Empty<string>(),
            countdownOverride: TimeSpan.Zero,
            skipCountdown: true);
    }

    private async Task HandleModUpdateScheduleRestartAsync(JsonElement data)
    {
        int minutes = Math.Max(1, _config.ModUpdateAutoRestart?.WarnMinutesBefore ?? 5);
        if (data.ValueKind == JsonValueKind.Object
            && data.TryGetProperty("minutes", out JsonElement m)
            && m.ValueKind == JsonValueKind.Number
            && m.TryGetInt32(out int parsed))
        {
            minutes = parsed;
        }
        else if (data.ValueKind == JsonValueKind.Object
                 && data.TryGetProperty("minutes", out JsonElement ms)
                 && ms.ValueKind == JsonValueKind.String
                 && int.TryParse(ms.GetString(), out int fromString))
        {
            minutes = fromString;
        }

        minutes = Math.Clamp(minutes, 1, 240);
        if (IsServerMaintenanceActive)
        {
            SendToWeb("log", ResolveMaintenanceBlockMessage("restart.cannotSchedule"));
            PushModUpdateRestartStatus();
            return;
        }

        await StartModUpdateRestartFlowAsync(
            updatedMods: Array.Empty<string>(),
            countdownOverride: TimeSpan.FromMinutes(minutes),
            skipCountdown: false);
    }

    private async Task RunScheduledModUpdateCheckAsync(bool fromManual)
    {
        if (_modUpdateCheckInFlight)
            return;

        _modUpdateCheckInFlight = true;
        try
        {
            List<string> ids = GetConfiguredWorkshopIds();
            if (ids.Count == 0)
            {
                SendToWeb("mod_update_check_result", new
                {
                    success = true,
                    fromManual,
                    updated = false,
                    mods = Array.Empty<string>(),
                    message = Ui("mods.noWorkshopIds")
                });
                return;
            }

            SendToWeb("log", fromManual
                ? Ui("mods.manualCheck")
                : Ui("mods.scheduledCheck"));

            ModUpdateChecker.ModUpdateCheckResult check =
                await ModUpdateChecker.CheckForUpdatedModsWithoutCommitAsync(
                    ids,
                    msg => SendToWeb("log", msg),
                    FormatUpdatedModLabel);

            IReadOnlyList<string> updated = check.UpdatedNames;
            string joined = string.Join(", ", updated);
            if (check.HasState && updated.Count > 0 && !check.HasPendingUpdates())
            {
                SendToWeb("mod_update_check_result", new
                {
                    success = true,
                    fromManual,
                    updated = false,
                    mods = Array.Empty<string>(),
                    message = Ui("mods.noUpdates")
                });
                return;
            }

            bool auto = _config.ModUpdateAutoRestart?.Enabled == true;
            if (auto
                && updated.Count > 0
                && _deferredModUpdateCheck is not null
                && _serverBootMonitor.Snapshot.State == ServerBootState.Starting)
            {
                string deferred = Ui("mods.restartDeferredMaintenance", joined);
                SendToWeb("log", deferred);
                if (fromManual)
                {
                    SendToWeb("mod_update_check_result", new
                    {
                        success = true,
                        fromManual,
                        updated = true,
                        mods = updated.ToList(),
                        message = deferred
                    });
                }
                return;
            }

            bool deferForMaintenance = ModUpdateCommitPolicy.ShouldDefer(
                hasUpdates: updated.Count > 0,
                autoRestartEnabled: auto,
                maintenanceActive: IsServerMaintenanceActive);

            if (deferForMaintenance)
            {
                string deferred = Ui("mods.restartDeferredMaintenance", joined);
                StoreDeferredModUpdateCheck(
                    check,
                    requiresNewLaunchOverride: _modUpdateRestartFlow.IsActive ? true : null);
                SendToWeb("log", deferred);
                if (fromManual)
                {
                    SendToWeb("mod_update_check_result", new
                    {
                        success = true,
                        fromManual,
                        updated = true,
                        mods = updated.ToList(),
                        message = deferred
                    });
                }
                return;
            }

            if (updated.Count == 0)
            {
                if (check.HasState)
                {
                    check.Commit(msg => SendToWeb("log", msg));
                    _deferredModUpdateCheck = null;
                }
                SendToWeb("mod_update_check_result", new
                {
                    success = true,
                    fromManual,
                    updated = false,
                    mods = Array.Empty<string>(),
                    message = Ui("mods.noUpdates")
                });
                return;
            }

            ServerBootSnapshot boot = _serverBootMonitor.Snapshot;
            if (auto && !ModUpdateCommitPolicy.CanStartAutoRestart(boot.State, IsRconConfigured()))
            {
                bool offline = boot.State == ServerBootState.Offline;
                bool firstNotice = _deferredModUpdateCheck is null;
                StoreDeferredModUpdateCheck(
                    check,
                    requiresNewLaunchOverride: true);
                string message = Ui(
                    offline ? "mods.restartDeferredOffline" : "mods.restartDeferredRcon",
                    joined);
                if (firstNotice)
                    SendToWeb("log", message);
                if (fromManual)
                {
                    SendToWeb("mod_update_check_result", new
                    {
                        success = true,
                        fromManual,
                        updated = true,
                        mods = updated.ToList(),
                        message
                    });
                }
                return;
            }

            SendToWeb("mod_update_check_result", new
            {
                success = true,
                fromManual,
                updated = true,
                mods = updated.ToList(),
                message = Ui("mods.updated", joined)
            });
            SendToWeb("log", Ui("mods.workshopUpdatesDetected", joined));

            if (auto)
            {
                StoreDeferredModUpdateCheck(check);
                await StartModUpdateRestartFlowAsync(
                    updatedMods: updated,
                    countdownOverride: null,
                    skipCountdown: false,
                    pendingState: check);
            }
            else
            {
                if (check.HasState)
                {
                    check.Commit(msg => SendToWeb("log", msg));
                    _deferredModUpdateCheck = null;
                }
                await NotifyDiscordEventAsync(
                    DiscordEventCatalog.ModsUpdated,
                    new Dictionary<string, string> { ["mods"] = joined });
            }
        }
        catch (Exception ex)
        {
            SendToWeb("mod_update_check_result", new
            {
                success = false,
                fromManual,
                updated = false,
                mods = Array.Empty<string>(),
                message = ex.Message
            });
            SendToWeb("log", Ui("mods.checkFailed", ex.Message));
        }
        finally
        {
            _modUpdateCheckInFlight = false;
        }
    }

    private void StoreDeferredModUpdateCheck(
        ModUpdateChecker.ModUpdateCheckResult check,
        bool? requiresNewLaunchOverride = null)
    {
        ServerBootSnapshot boot = _serverBootMonitor.Snapshot;
        _deferredModUpdateCheck = check;
        _deferredModUpdateLaunchId = boot.LaunchId;
        _deferredModUpdateRequiresNewLaunch = requiresNewLaunchOverride
            ?? boot.State != ServerBootState.Starting;
        TryCommitDeferredModUpdateCheck(boot);
    }

    private void TryCommitDeferredModUpdateCheck(ServerBootSnapshot? snapshot = null)
    {
        if (_deferredModUpdateCheck is null)
            return;

        ServerBootSnapshot boot = snapshot ?? _serverBootMonitor.Snapshot;
        if (!ModUpdateCommitPolicy.ShouldCommitDeferred(
                boot.State,
                boot.LaunchId,
                _deferredModUpdateLaunchId,
                _deferredModUpdateRequiresNewLaunch,
                boot.IsManagedLaunch))
        {
            return;
        }

        CommitDeferredModUpdateCheck();
    }

    private void CommitDeferredModUpdateCheck()
    {
        ModUpdateChecker.ModUpdateCheckResult? check = _deferredModUpdateCheck;
        _deferredModUpdateCheck = null;
        check?.Commit(msg => SendToWeb("log", msg));
    }

    private async Task StartModUpdateRestartFlowAsync(
        IReadOnlyList<string> updatedMods,
        TimeSpan? countdownOverride,
        bool skipCountdown,
        ModUpdateChecker.ModUpdateCheckResult? pendingState = null)
    {
        string? batPath = ResolveStartBatPath();
        if (batPath is null)
        {
            if (_deferredModUpdateCheck is not null)
                _deferredModUpdateRequiresNewLaunch = true;

            SendToWeb("log", Ui("mods.restartAbortedNoBat"));
            SendToWeb("mod_update_check_result", new
            {
                success = false,
                message = Ui("server.startBatMissing")
            });
            return;
        }

        if (IsServerMaintenanceActive)
        {
            if (_deferredModUpdateCheck is not null)
                _deferredModUpdateRequiresNewLaunch = true;

            SendToWeb("log", ResolveMaintenanceBlockMessage("mods.restartAbortedInProgress"));
            return;
        }

        ModUpdateAutoRestartConfig settings = _config.ModUpdateAutoRestart ?? new ModUpdateAutoRestartConfig();
        _modUpdateStatusTimer.Start();
        PushModUpdateRestartStatus();

        string modsJoined = string.Join(", ", updatedMods);
        _ = NotifyDiscordEventAsync(
            DiscordEventCatalog.ModsUpdated,
            new Dictionary<string, string> { ["mods"] = modsJoined });

        _activeModFlowDeferredCheck = pendingState;
        try
        {
            await _modUpdateRestartFlow.RunAsync(
                settings,
                updatedMods,
                countdownOverride,
                skipCountdown,
                async command =>
                {
                    string response = await _rconManager.SendCommandAsync(
                        _config.RconHost,
                        _config.RconPort,
                        _config.RconPassword,
                        command);
                    SendToWeb("log", Ui("rcon.prefix", $"{command} → {response}"));
                    return response;
                },
                GetOnlinePlayerCountAsync,
                async ct =>
                {
                    _restartInProgress = true;
                    try
                    {
                        await RunCleanSaveQuitStartAsync(batPath, ct, RestartReasons.ModUpdate);
                    }
                    finally
                    {
                        _restartInProgress = false;
                    }
                },
                msg =>
                {
                    SendToWeb("log", msg);
                    SendToWeb("server_console", new { line = msg });
                });
        }
        finally
        {
            if (ReferenceEquals(_activeModFlowDeferredCheck, pendingState))
                _activeModFlowDeferredCheck = null;
        }
    }

}
