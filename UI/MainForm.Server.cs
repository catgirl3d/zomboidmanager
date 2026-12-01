using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ZomboidManager;

public partial class MainForm
{
    private void WireServerProcessEvents()
    {
        _serverProcessManager.LogReceived += line =>
        {
            try
            {
                SendToWeb("server_console", new { line });
                _serverStartupWatcher?.ObserveLine(line);
            }
            catch
            {
                // never crash host from console piping
            }
        };
        _serverProcessManager.ProcessExited += () =>
        {
            try
            {
                ClearServerBootState();
                SendToWeb("server_console", new { line = Ui("server.processExited") });
                if (!_restartInProgress && !_userStopInProgress)
                    _statsCollector.NotifyUnexpectedExit();
                // Cheap online/offline only — may fire while Server tab is hidden.
                _ = HandleGetServerStatusAsync(includePlayers: false);
            }
            catch
            {
                // ignore
            }
        };
    }

    private string? ResolveStartBatPath()
    {
        string batPath = Path.Combine(_config.ServerPath ?? string.Empty, _config.StartBat ?? string.Empty);
        return File.Exists(batPath) ? batPath : null;
    }

    private void HandleStartServer()
    {
        try
        {
            if (_restartInProgress || _userStopInProgress || _modUpdateRestartFlow.IsActive)
            {
                SendToWeb("server_action_result", new
                {
                    success = false,
                    message = Ui("restart.inProgress")
                });
                return;
            }

            string? batPath = ResolveStartBatPath();
            if (batPath is null)
            {
                SendToWeb("server_action_result", new
                {
                    success = false,
                    message = Ui("server.startBatMissing")
                });
                return;
            }

            bool javaRunning = _serverProcessManager.IsPzServerJavaRunning();

            if (javaRunning || _serverProcessManager.IsManagedProcessRunning)
            {
                SendToWeb("server_console", new
                {
                    line = Ui("server.alreadyOnline")
                });
                SendToWeb("server_action_result", new
                {
                    success = false,
                    message = Ui("server.alreadyOnlineShort")
                });
                return;
            }

            SendToWeb("server_console", new { line = Ui("server.starting", batPath) });
            Process process = _serverProcessManager.StartServer(batPath, embedConsole: true);
            SendToWeb("server_console", new { line = Ui("server.consoleOpened", process.Id) });
            SendToWeb("server_action_result", new
            {
                success = true,
                message = Ui("server.startRequested")
            });
            ArmServerStartedDiscordWatch();
            _ = HandleGetServerStatusAsync();
        }
        catch (Exception ex)
        {
            SendToWeb("server_console", new { line = Ui("server.startFailed", ex.Message) });
            SendToWeb("server_action_result", new { success = false, message = ex.Message });
        }
    }

    private async Task HandleStopServerAsync()
    {
        if (_restartInProgress || _userStopInProgress || _modUpdateRestartFlow.IsActive)
        {
            SendToWeb("server_action_result", new
            {
                success = false,
                message = Ui("restart.inProgress")
            });
            return;
        }

        _userStopInProgress = true;
        try
        {
            CancelServerStartedDiscordWatch();
            SendToWeb("server_console", new { line = Ui("server.stoppingRcon") });
            string response = await _rconManager.SendCommandAsync(
                _config.RconHost, _config.RconPort, _config.RconPassword, "quit");
            SendToWeb("server_console", new { line = Ui("rcon.prefix", response) });
            await Task.Delay(8000);

            foreach (string message in _serverProcessManager.KillServerTree())
                SendToWeb("server_console", new { line = message });

            SendToWeb("server_action_result", new { success = true, message = Ui("server.stopCompleted") });
            await HandleGetServerStatusAsync();
        }
        catch (Exception ex)
        {
            SendToWeb("server_action_result", new { success = false, message = ex.Message });
        }
        finally
        {
            _userStopInProgress = false;
        }
    }

    private async Task ExecuteStopOnlyAsync()
    {
        string response = await _rconManager.SendCommandAsync(
            _config.RconHost, _config.RconPort, _config.RconPassword, "quit");
        SendToWeb("server_console", new { line = Ui("rcon.prefix", response) });
        await Task.Delay(15000);

        if (_serverProcessManager.IsPzServerJavaRunning())
        {
            foreach (string message in _serverProcessManager.KillServerTree())
                SendToWeb("server_console", new { line = message });
        }

        await HandleGetServerStatusAsync();
    }

    private void HandleUpdateServer()
    {
        if (_steamCmdUpdateInFlight)
        {
            SendToWeb("log", Ui("steamcmd.alreadyRunning"));
            PushSteamCmdUpdateStatus(true, Ui("steamcmd.statusInProgress"));
            return;
        }

        string steamCmdPath = string.IsNullOrWhiteSpace(_config.SteamCmdPath)
            ? "C:\\steamcmd\\steamcmd.exe"
            : _config.SteamCmdPath;

        if (!File.Exists(steamCmdPath))
        {
            SendToWeb("log", Ui("steamcmd.notFound", steamCmdPath));
            return;
        }

        SendToWeb("confirm_update", new
        {
            message = Ui("steamcmd.confirm")
        });
    }

    private void PushSteamCmdUpdateStatus(bool active, string? label = null)
    {
        SendToWeb("steamcmd_update_status", new
        {
            active,
            label = label ?? string.Empty
        });
    }

    private void ForwardSteamCmdLine(string? line)
    {
        if (string.IsNullOrEmpty(line))
            return;

        if (!SteamCmdConsoleFilter.ShouldForwardToConsole(line))
            return;

        string? progress = SteamCmdConsoleFilter.FormatProgressLine(line);
        SendToWeb("server_console", new { line = progress ?? line });
    }

    private async Task HandleUpdateServerConfirmedAsync()
    {
        if (_steamCmdUpdateInFlight)
        {
            SendToWeb("log", Ui("steamcmd.alreadyRunning"));
            return;
        }

        _steamCmdUpdateInFlight = true;
        SteamCmdConsoleFilter.ResetProgressTracking();
        PushSteamCmdUpdateStatus(true, Ui("steamcmd.statusChecking"));

        try
        {
            string steamCmdPath = string.IsNullOrWhiteSpace(_config.SteamCmdPath)
                ? "C:\\steamcmd\\steamcmd.exe"
                : _config.SteamCmdPath;
            string serverPath = _config.ServerPath ?? string.Empty;

            if (string.IsNullOrWhiteSpace(serverPath))
            {
                SendToWeb("server_console", new { line = Ui("steamcmd.serverPathMissing") });
                SendToWeb("log", Ui("steamcmd.serverPathMissing"));
                return;
            }

            SendToWeb("server_console", new { line = Ui("steamcmd.checking") });

            SteamCmdUpdateCheckResult preCheck = await SteamCmdUpdateHelper.CheckUpdateNeededAsync(
                serverPath,
                steamCmdPath,
                _config.SteamUpdateBranch,
                _config.ZomboidDataPath,
                _config.UiLanguage);

            SendToWeb("server_console", new { line = preCheck.Message });

            if (!preCheck.NeedsUpdate && preCheck.CheckSucceeded)
            {
                SendToWeb("log", preCheck.Message);
                SendToWeb("toast_success", new { message = Ui("steamcmd.toastUpToDate") });
                return;
            }

            PushSteamCmdUpdateStatus(true, Ui("steamcmd.statusStopping"));
            SendToWeb("server_console", new { line = Ui("steamcmd.stoppingServer") });
            await ExecuteStopOnlyAsync();

            PushSteamCmdUpdateStatus(true, Ui("steamcmd.statusRunning"));
            SendToWeb("server_console", new { line = Ui("steamcmd.running") });
            SendToWeb("log", Ui("steamcmd.running"));

            string updateBranch = SteamCmdUpdateHelper.GetEffectiveBranch(_config.SteamUpdateBranch);
            string? steamDir = Path.GetDirectoryName(steamCmdPath);
            var startInfo = new ProcessStartInfo
            {
                FileName = steamCmdPath,
                Arguments = SteamCmdUpdateHelper.BuildUpdateArguments(serverPath, updateBranch),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
                StandardErrorEncoding = System.Text.Encoding.UTF8
            };

            if (!string.IsNullOrWhiteSpace(steamDir) && Directory.Exists(steamDir))
                startInfo.WorkingDirectory = steamDir;

            using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };

            process.OutputDataReceived += (_, e) => ForwardSteamCmdLine(e.Data);
            process.ErrorDataReceived += (_, e) => ForwardSteamCmdLine(e.Data);

            if (!process.Start())
            {
                SendToWeb("server_console", new { line = Ui("steamcmd.couldNotStart") });
                SendToWeb("log", Ui("steamcmd.couldNotStart"));
                return;
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();

            int exitCode = process.ExitCode;
            if (exitCode == 0)
            {
                string? updatedVersion = SteamCmdUpdateHelper.ReadInstalledGameVersion(
                    serverPath,
                    _config.ZomboidDataPath);
                string versionNote = string.IsNullOrWhiteSpace(updatedVersion)
                    ? Ui("steamcmd.finishedStartServer")
                    : Ui("steamcmd.finishedVersion", updatedVersion);
                SendToWeb("server_console", new { line = Ui("steamcmd.finished") + versionNote });
                SendToWeb("log", Ui("steamcmd.finished") + versionNote);
                SendToWeb("toast_success", new { message = Ui("steamcmd.toastSuccess") });
            }
            else
            {
                SendToWeb("server_console", new { line = Ui("steamcmd.errorCode", exitCode) });
                SendToWeb("log", Ui("steamcmd.errorCode", exitCode));
            }
        }
        catch (Exception ex)
        {
            SendToWeb("server_console", new { line = Ui("steamcmd.failed", ex.Message) });
            SendToWeb("log", Ui("steamcmd.failed", ex.Message));
        }
        finally
        {
            _steamCmdUpdateInFlight = false;
            PushSteamCmdUpdateStatus(false);
        }
    }

    private void CancelServerStartedDiscordWatch()
    {
        try
        {
            _serverStartupWatchCts?.Cancel();
            _serverStartupWatchCts?.Dispose();
        }
        catch
        {
            // ignore
        }

        _serverStartupWatchCts = null;
        _serverStartupWatcher = null;
        ClearServerBootState();
    }

    private void ClearServerBootState()
    {
        _awaitingServerReady = false;
        _serverReadyConfirmed = false;
    }

    private void MarkServerBootStarting()
    {
        _awaitingServerReady = true;
        _serverReadyConfirmed = false;
    }

    private void MarkServerBootReady()
    {
        _awaitingServerReady = false;
        _serverReadyConfirmed = true;
    }

    /// <summary>
    /// UI status: Online only after SERVER STARTED (or Java already up outside our boot watch).
    /// Starting while we wait for that marker after a manager launch.
    /// </summary>
    private string ResolveServerUiStatus(bool javaOnline)
    {
        if (!javaOnline)
            return "offline";
        if (_serverReadyConfirmed)
            return "online";
        if (_awaitingServerReady)
            return "starting";
        if (_serverProcessManager.IsManagedProcessRunning)
            return "starting";
        return "online";
    }

    /// <summary>
    /// After any StartServer call: Discord "back online" only when the PZ log marker appears
    /// (not when the console process starts). Shared by manual start, scheduled/manual restart,
    /// and mod-update auto-restart.
    /// </summary>
    private void ArmServerStartedDiscordWatch(
        IReadOnlyDictionary<string, string>? placeholders = null)
    {
        CancelServerStartedDiscordWatch();
        MarkServerBootStarting();
        _ = HandleGetServerStatusAsync(includePlayers: false);

        var cts = new CancellationTokenSource();
        _serverStartupWatchCts = cts;
        var watcher = new ServerStartupWatcher();
        _serverStartupWatcher = watcher;

        Dictionary<string, string>? vars = placeholders is null
            ? null
            : new Dictionary<string, string>(placeholders, StringComparer.OrdinalIgnoreCase);

        _ = Task.Run(async () =>
        {
            try
            {
                bool found = await watcher.WaitAsync(
                    ResolveServerStartupLogRoots(),
                    ServerStartupWatcher.DefaultTimeout,
                    cts.Token,
                    msg =>
                    {
                        try
                        {
                            SendToWeb("server_console", new { line = msg });
                        }
                        catch
                        {
                            // ignore
                        }
                    });

                if (cts.IsCancellationRequested)
                    return;

                if (found)
                {
                    MarkServerBootReady();
                    await NotifyDiscordEventAsync(DiscordEventCatalog.ServerRestarted, vars);
                    await HandleGetServerStatusAsync(includePlayers: false);
                    return;
                }

                _awaitingServerReady = false;
                SendToWeb("server_console", new { line = Ui("server.startedMarkerTimeout") });
                SendToWeb("log", Ui("server.startedMarkerTimeout"));
                await HandleGetServerStatusAsync(includePlayers: false);
            }
            catch (OperationCanceledException)
            {
                // superseded or form closing
            }
            catch (Exception ex)
            {
                try
                {
                    SendToWeb("log", Ui("server.startedMarkerWatchFailed", ex.Message));
                }
                catch
                {
                    // ignore
                }
            }
        });
    }

    private IEnumerable<string> ResolveServerStartupLogRoots()
    {
        var roots = new List<string>();
        void Add(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;
            string full = Path.GetFullPath(path.Trim());
            if (!roots.Contains(full, StringComparer.OrdinalIgnoreCase))
                roots.Add(full);
        }

        Add(_config.ServerPath);
        Add(_config.ZomboidDataPath);
        Add(_config.ZomboidUserPath);
        Add(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Zomboid"));
        return roots;
    }

    private async Task HandleGetPlayerListAsync()
    {
        try
        {
            string response = await _rconManager.SendCommandAsync(
                _config.RconHost, _config.RconPort, _config.RconPassword, "players");

            if (string.IsNullOrWhiteSpace(response)
                || response.StartsWith("RCON error", StringComparison.OrdinalIgnoreCase))
            {
                SendToWeb("player_list", new
                {
                    success = false,
                    message = string.IsNullOrWhiteSpace(response) ? Ui("rcon.noRconResponse") : response,
                    raw = response ?? "",
                    players = Array.Empty<object>()
                });
                return;
            }

            List<PlayerInfo> players = PlayerListParser.Parse(response);
            SendToWeb("player_list", new
            {
                success = true,
                raw = response,
                players = players.Select(p => new
                {
                    name = p.Name,
                    steamId = p.SteamId,
                    status = "online",
                    raw = p.Raw
                })
            });
        }
        catch (Exception ex)
        {
            SendToWeb("player_list", new
            {
                success = false,
                message = ex.Message,
                players = Array.Empty<object>()
            });
        }
    }

    private async Task HandlePlayerActionAsync(JsonElement data)
    {
        try
        {
            string action = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("action", out JsonElement a) ? a.GetString() ?? "" : "";
            string player = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("player", out JsonElement p) ? p.GetString()?.Trim() ?? "" : "";
            string reason = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("reason", out JsonElement r) ? r.GetString()?.Trim() ?? "" : "";
            string level = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("level", out JsonElement l) ? l.GetString()?.Trim() ?? "" : "";
            string password = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("password", out JsonElement pw) ? pw.GetString()?.Trim() ?? "" : "";
            string message = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("message", out JsonElement m) ? m.GetString()?.Trim() ?? "" : "";
            string steamId = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("steamId", out JsonElement sid) ? sid.GetString()?.Trim() ?? "" : "";
            string itemId = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("itemId", out JsonElement item) ? item.GetString()?.Trim() ?? "" : "";
            string quantity = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("quantity", out JsonElement qty) ? qty.GetString()?.Trim() ?? "" : "";
            string skill = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("skill", out JsonElement sk) ? sk.GetString()?.Trim() ?? "" : "";
            string xpAmount = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("xpAmount", out JsonElement xp) ? xp.GetString()?.Trim() ?? "" : "";
            string targetPlayer = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("targetPlayer", out JsonElement tp) ? tp.GetString()?.Trim() ?? "" : "";
            string flag = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("flag", out JsonElement fl) ? fl.GetString()?.Trim() ?? "-true" : "-true";
            if (flag is not ("-true" or "-false"))
                flag = "-true";

            int qtyNum = 1;
            if (!string.IsNullOrWhiteSpace(quantity) && int.TryParse(quantity, out int parsedQty) && parsedQty > 0)
                qtyNum = parsedQty;

            string command = action.ToLowerInvariant() switch
            {
                "kick" when !string.IsNullOrWhiteSpace(player) =>
                    string.IsNullOrWhiteSpace(reason)
                        ? $"kickuser \"{player}\""
                        : $"kickuser \"{player}\" -r \"{reason}\"",
                "ban" when !string.IsNullOrWhiteSpace(player) =>
                    string.IsNullOrWhiteSpace(reason)
                        ? $"banuser \"{player}\" true"
                        : $"banuser \"{player}\" -r \"{reason}\" true",
                "banid" when !string.IsNullOrWhiteSpace(steamId) => $"banid {steamId} true",
                "unban" when !string.IsNullOrWhiteSpace(player) => $"unbanuser \"{player}\"",
                "unbanid" when !string.IsNullOrWhiteSpace(steamId) => $"unbanid {steamId}",
                "setaccess" when !string.IsNullOrWhiteSpace(player) && !string.IsNullOrWhiteSpace(level) =>
                    $"setaccesslevel \"{player}\" {level}",
                "godmode" when !string.IsNullOrWhiteSpace(player) =>
                    $"godmodeplayer \"{player}\" {flag}",
                "invisible" when !string.IsNullOrWhiteSpace(player) =>
                    $"invisibleplayer \"{player}\" {flag}",
                "teleport_to" when !string.IsNullOrWhiteSpace(player) && !string.IsNullOrWhiteSpace(targetPlayer) =>
                    $"teleportplayer \"{player}\" \"{targetPlayer}\"",
                "additem" when !string.IsNullOrWhiteSpace(player) && !string.IsNullOrWhiteSpace(itemId) =>
                    $"additem \"{player}\" \"{itemId}\" {qtyNum}",
                "addxp" when !string.IsNullOrWhiteSpace(player) && !string.IsNullOrWhiteSpace(skill) && !string.IsNullOrWhiteSpace(xpAmount) =>
                    $"addxp \"{player}\" {skill} {xpAmount}",
                "whitelist_add" when !string.IsNullOrWhiteSpace(player) && !string.IsNullOrWhiteSpace(password) =>
                    $"adduser \"{SanitizeRconToken(player)}\" \"{SanitizeRconToken(password)}\"",
                "whitelist_remove" when !string.IsNullOrWhiteSpace(player) =>
                    $"removeuserfromwhitelist \"{SanitizeRconToken(player)}\"",
                "servermsg" when !string.IsNullOrWhiteSpace(message) => $"servermsg \"{message}\"",
                _ => string.Empty
            };

            if (string.IsNullOrWhiteSpace(command))
            {
                SendToWeb("player_action_result", new { success = false, message = Ui("player.invalidAction") });
                return;
            }

            string response = await _rconManager.SendCommandAsync(
                _config.RconHost, _config.RconPort, _config.RconPassword, command);

            bool ok = !string.IsNullOrWhiteSpace(response)
                && !response.StartsWith("RCON error", StringComparison.OrdinalIgnoreCase);

            SendToWeb("player_action_result", new
            {
                success = ok,
                message = response,
                command
            });
            SendToWeb("server_console", new { line = $"> {command}" });
            SendToWeb("server_console", new { line = response });

            if (action is "kick" or "ban" or "unban" or "setaccess" or "whitelist_add" or "whitelist_remove")
            {
                await HandleGetPlayerListAsync();
                HandleGetWhitelist();
            }
        }
        catch (Exception ex)
        {
            SendToWeb("player_action_result", new { success = false, message = ex.Message });
        }
    }

    private void HandleGetWhitelist()
    {
        try
        {
            bool? openJoin = WhitelistStore.ReadOpenJoinAllowed(_config);
            (bool success, string message, List<WhitelistUser> users, string? dbPath) =
                WhitelistStore.ReadUsers(_config);

            SendToWeb("whitelist_data", new
            {
                success,
                message,
                dbPath = dbPath ?? "",
                worldName = WhitelistStore.ResolveWorldName(_config) ?? "",
                openJoin,
                users = users.Select(u => new
                {
                    username = u.Username,
                    accessLevel = u.AccessLevel,
                    steamId = u.SteamId,
                    banned = u.Banned,
                    extra = u.Extra
                })
            });
        }
        catch (Exception ex)
        {
            SendToWeb("whitelist_data", new
            {
                success = false,
                message = ex.Message,
                users = Array.Empty<object>(),
                openJoin = (bool?)null
            });
        }
    }

    private static string SanitizeRconToken(string value)
    {
        return (value ?? "").Replace("\"", "").Replace("\r", "").Replace("\n", "").Trim();
    }

    private async Task HandleTestRconConnectionAsync()
    {
        try
        {
            string response = await _rconManager.SendCommandAsync(
                _config.RconHost,
                _config.RconPort,
                _config.RconPassword,
                "players");

            if (string.IsNullOrWhiteSpace(response)
                || response.StartsWith("RCON error:", StringComparison.OrdinalIgnoreCase))
            {
                string errorText = string.IsNullOrWhiteSpace(response)
                    ? Ui("rcon.noResponse")
                    : response["RCON error:".Length..].Trim();

                SendToWeb("rcon_test_result", new
                {
                    success = false,
                    message = errorText
                });
                return;
            }

            SendToWeb("rcon_test_result", new
            {
                success = true,
                message = Ui("rcon.connectionOk")
            });
        }
        catch (Exception ex)
        {
            SendToWeb("rcon_test_result", new
            {
                success = false,
                message = ex.Message
            });
        }
    }

    private async Task HandleSendRconCommandAsync(JsonElement data)
    {
        string command = string.Empty;
        if (data.ValueKind == JsonValueKind.Object
            && data.TryGetProperty("command", out JsonElement commandElement)
            && commandElement.ValueKind == JsonValueKind.String)
        {
            command = commandElement.GetString()?.Trim() ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(command))
        {
            SendToWeb("rcon_response", new { success = false, response = Ui("rcon.noCommand") });
            return;
        }

        string response = await _rconManager.SendCommandAsync(
            _config.RconHost,
            _config.RconPort,
            _config.RconPassword,
            command);

        bool success = !string.IsNullOrWhiteSpace(response)
            && !response.StartsWith("RCON error", StringComparison.OrdinalIgnoreCase);

        SendToWeb("rcon_response", new
        {
            success,
            response = string.IsNullOrWhiteSpace(response) ? Ui("rcon.emptyResponse") : response
        });
    }

    private bool IsJavaServerOnline() => _serverProcessManager.IsPzServerJavaRunning();

    private async Task HandleGetServerStatusAsync(bool includePlayers = true)
    {
        bool javaOnline = IsJavaServerOnline();
        string status = ResolveServerUiStatus(javaOnline);

        string players = "–";
        int playerCount = 0;
        int maxPlayers = TryGetConfiguredMaxPlayers();
        // RCON only works reliably once the server has finished booting.
        if (includePlayers && status == "online" && !string.IsNullOrWhiteSpace(_config.RconPassword))
        {
            try
            {
                Task<string> rconTask = _rconManager.SendCommandAsync(
                    _config.RconHost,
                    _config.RconPort,
                    _config.RconPassword,
                    "players");

                Task completed = await Task.WhenAny(rconTask, Task.Delay(TimeSpan.FromSeconds(4)));
                if (completed == rconTask)
                {
                    string response = await rconTask;
                    if (string.IsNullOrWhiteSpace(response)
                        || response.StartsWith("RCON error", StringComparison.OrdinalIgnoreCase))
                    {
                        players = "–";
                    }
                    else
                    {
                        players = response.Trim();
                        playerCount = CountPlayersFromRcon(response);
                    }
                }
            }
            catch
            {
                players = "–";
            }
        }

        string lastRestart = _lastRestartTime.HasValue
            ? _lastRestartTime.Value.ToString("dd.MM.yyyy HH:mm:ss")
            : Ui("server.noRestartYet");

        var payload = new
        {
            status,
            address = $"{_config.RconHost}:{_config.RconPort}",
            players,
            playerCount,
            maxPlayers,
            lastRestart
        };

        SendToWeb("server_status", payload);
    }

    private static int CountPlayersFromRcon(string response)
    {
        var header = System.Text.RegularExpressions.Regex.Match(
            response,
            @"Players connected\s*\((\d+)\)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (header.Success && int.TryParse(header.Groups[1].Value, out int fromHeader))
            return fromHeader;

        return PlayerListParser.Parse(response).Count;
    }

    private int TryGetConfiguredMaxPlayers()
    {
        try
        {
            string? path = _config.LastIniFilePath;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return 0;

            Dictionary<string, string> ini = IniManager.ReadIni(path);
            if (ini.TryGetValue("MaxPlayers", out string? raw)
                && int.TryParse(raw, out int max)
                && max > 0)
            {
                return max;
            }
        }
        catch
        {
            // ignore
        }

        return 0;
    }

    private async Task<int> GetOnlinePlayerCountAsync()
    {
        string response = await _rconManager.SendCommandAsync(
            _config.RconHost,
            _config.RconPort,
            _config.RconPassword,
            "players");

        if (string.IsNullOrWhiteSpace(response)
            || response.StartsWith("RCON error", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(response) ? "Empty RCON players response." : response);
        }

        return PlayerListParser.Parse(response).Count;
    }

    private async Task<int?> TryGetPlayerCountAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_config.RconPassword))
                return null;

            string response = await _rconManager.SendCommandAsync(
                _config.RconHost,
                _config.RconPort,
                _config.RconPassword,
                "players");

            if (string.IsNullOrWhiteSpace(response)
                || response.StartsWith("RCON error", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return PlayerListParser.Parse(response).Count;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Shared clean shutdown + start used by scheduled/manual restart and mod-update restart.
    /// </summary>
}
