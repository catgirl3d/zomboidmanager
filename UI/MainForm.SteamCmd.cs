using System.Text.Json;

namespace ZomboidManager;

public partial class MainForm
{
    private bool _steamCmdDownloadInFlight;

    /// <summary>
    /// Resolves the configured or auto-detected SteamCMD path and persists a detected path.
    /// </summary>
    private string? ResolveSteamCmdPath()
    {
        string? resolved = SteamCmdLocator.Resolve(_config.SteamCmdPath, _config.ServerPath);
        if (resolved is null)
            return null;

        if (!string.Equals(resolved, _config.SteamCmdPath, StringComparison.OrdinalIgnoreCase))
        {
            _config.SteamCmdPath = resolved;
            try
            {
                ConfigManager.SaveImmediately(_config);
            }
            catch
            {
                // The detected path is still used for the current action.
            }
        }

        return resolved;
    }

    private async Task HandleDownloadSteamCmdAsync(JsonElement data)
    {
        bool thenUpdate = ReadSteamCmdFlag(data, "thenUpdate");

        if (_steamCmdDownloadInFlight)
        {
            SendToWeb("steamcmd_download_status", new
            {
                active = true,
                success = false,
                message = Ui("steamcmd.downloadBusy")
            });
            return;
        }

        _steamCmdDownloadInFlight = true;
        bool installed = false;
        try
        {
            SteamCmdInstallResult result = await SteamCmdInstaller.InstallAsync(
                SteamCmdLocator.ManagedDirectory,
                progress => PushSteamCmdDownloadStatus(true, progress),
                CancellationToken.None);

            if (!result.Success)
            {
                PushSteamCmdDownloadStatus(
                    false,
                    message: Ui("steamcmd.installFailed", result.Message),
                    success: false);
                return;
            }

            _config.SteamCmdPath = result.ExecutablePath ?? SteamCmdLocator.ManagedExecutablePath;
            ConfigManager.Save(_config);

            PushSteamCmdDownloadStatus(
                false,
                message: Ui("steamcmd.installed"),
                success: true,
                path: _config.SteamCmdPath);
            SendToWeb("log", Ui("steamcmd.installed"));
            installed = true;
        }
        catch (Exception ex)
        {
            PushSteamCmdDownloadStatus(
                false,
                message: Ui("steamcmd.installFailed", ex.Message),
                success: false);
        }
        finally
        {
            _steamCmdDownloadInFlight = false;
        }

        if (installed && thenUpdate)
            HandleUpdateServer();
    }

    private void PushSteamCmdDownloadStatus(
        bool active,
        SteamCmdInstallProgress? progress = null,
        string? message = null,
        bool success = false,
        string? path = null)
    {
        string text = message ?? string.Empty;
        if (text.Length == 0 && progress is not null)
        {
            text = progress.Phase switch
            {
                "download" => Ui("steamcmd.downloading", progress.Percent ?? 0),
                "extract" => Ui("steamcmd.extracting"),
                "bootstrap" => Ui("steamcmd.bootstrapping"),
                "selfupdate" => Ui("steamcmd.selfUpdate"),
                _ => string.Empty
            };
        }

        SendToWeb("steamcmd_download_status", new
        {
            active,
            success,
            percent = progress?.Percent,
            message = text,
            path = path ?? string.Empty
        });
    }

    private static bool ReadSteamCmdFlag(JsonElement data, string name)
    {
        if (data.ValueKind != JsonValueKind.Object
            || !data.TryGetProperty(name, out JsonElement value))
        {
            return false;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String => bool.TryParse(value.GetString(), out bool parsed) && parsed,
            _ => false
        };
    }
}
