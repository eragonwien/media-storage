using System.Diagnostics;
using System.Net.Security;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using MediaStorage.Api.Common.Updates;
using MediaStorage.Api.Features.Updates;
using Microsoft.Extensions.Logging.Abstractions;

namespace MediaStorage.Api.Common.System;

public static class CliServiceManager
{
    public const string DefaultServiceName = "mediastorage";
    private const string DefaultServiceDescription = "Media Storage Service";
    private const string DefaultServiceUser = "mediastorage";
    private const string DefaultStoragePath = "/var/data/mediastorage/users";
    private const string DefaultDbPath = "/var/data/mediastorage/db/mediastorage.db";

    [DllImport("libc", SetLastError = true)]
    private static extern uint geteuid();

    public static async Task<int?> TryHandleCommandAsync(string[] args, IConfiguration configuration)
    {
        if (args.Length == 0) return null;

        var command = args[0].ToLowerInvariant().TrimStart('-');

        // Support syntax like: MediaStorage.Api service <subcommand>
        string? subCommand = null;
        if ((command == "service" || command == "svc") && args.Length > 1)
        {
            subCommand = args[1].ToLowerInvariant().TrimStart('-');
        }

        var activeCommand = subCommand ?? command;

        return activeCommand switch
        {
            "install" or "register" => await HandleInstallAsync(args, configuration),
            "uninstall" or "remove" => await HandleUninstallAsync(args, configuration),
            "start" => HandleStart(args),
            "stop" => HandleStop(args),
            "status" or "info" => await HandleStatusAsync(args, configuration),
            "autostart" => HandleAutostart(args),
            "check-update" or "check-updates" => await HandleCheckUpdateAsync(configuration),
            "update" or "upgrade" => await HandleUpdateAsync(args, configuration),
            "help" or "h" or "?" => HandleHelp(),
            _ => null
        };
    }

    private static bool IsRootUser()
    {
        if (!OperatingSystem.IsLinux()) return false;
        try
        {
            return geteuid() == 0;
        }
        catch
        {
            return string.Equals(Environment.UserName, "root", StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string GetArgValue(string[] args, string flag, string fallback = "")
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }
        return fallback;
    }

    private static string ResolveServiceName(string[] args)
    {
        var custom = GetArgValue(args, "--service-name");
        return string.IsNullOrWhiteSpace(custom) ? DefaultServiceName : custom.Trim();
    }

    private static async Task<int> HandleInstallAsync(string[] args, IConfiguration configuration)
    {
        Console.WriteLine("=================================================");
        Console.WriteLine("Media Storage - Systemd Service Registration");
        Console.WriteLine("=================================================");

        if (!OperatingSystem.IsLinux())
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Warning: systemctl service registration is designed for Linux systems with systemd.");
            Console.WriteLine("On Windows, you can run MediaStorage directly as a console application or configure a Windows Service.");
            Console.ResetColor();
            return 1;
        }

        if (!IsRootUser())
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: Root/sudo privileges are required to register systemd services.");
            Console.WriteLine("Please execute with: sudo MediaStorage.Api install [options]");
            Console.ResetColor();
            return 1;
        }

        var serviceName = ResolveServiceName(args);
        var serviceFile = $"/etc/systemd/system/{serviceName}.service";

        // Determine executable path and working directory
        var binaryPath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(binaryPath))
        {
            binaryPath = Environment.GetCommandLineArgs()[0];
        }
        binaryPath = Path.GetFullPath(binaryPath);
        var workingDir = GetArgValue(args, "--working-dir", Path.GetDirectoryName(binaryPath) ?? "/opt/mediastorage/current");

        var execStart = binaryPath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
            ? $"/usr/bin/dotnet {binaryPath}"
            : binaryPath;

        // Determine service user
        var user = GetArgValue(args, "--user", DefaultServiceUser);

        // Determine storage and database paths
        var storagePath = GetArgValue(args, "--storage");
        if (string.IsNullOrWhiteSpace(storagePath))
        {
            storagePath = configuration["Storage:BasePath"];
            if (string.IsNullOrWhiteSpace(storagePath)) storagePath = DefaultStoragePath;
        }

        var dbPath = GetArgValue(args, "--db");
        if (string.IsNullOrWhiteSpace(dbPath))
        {
            dbPath = configuration["Storage:DatabasePath"];
            if (string.IsNullOrWhiteSpace(dbPath)) dbPath = DefaultDbPath;
        }

        Console.WriteLine($"Service Name:    {serviceName}");
        Console.WriteLine($"Binary Exec:     {execStart}");
        Console.WriteLine($"Working Dir:     {workingDir}");
        Console.WriteLine($"Service User:    {user}");
        Console.WriteLine($"Storage Path:    {storagePath}");
        Console.WriteLine($"Database Path:   {dbPath}");

        // Create service user if it does not exist
        if (user != "root")
        {
            var (userCheckCode, _, _) = RunCommand("id", $"-u {user}");
            if (userCheckCode != 0)
            {
                Console.WriteLine($"Creating system service user '{user}'...");
                var (userAddCode, _, userAddErr) = RunCommand("useradd", $"-r -s /bin/false -d {workingDir} {user}");
                if (userAddCode != 0)
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"Warning: Failed to create user '{user}': {userAddErr}. Continuing with current user.");
                    Console.ResetColor();
                }
            }
        }

        // Create storage and database directories
        try
        {
            Directory.CreateDirectory(workingDir);
            Directory.CreateDirectory(storagePath);
            var dbDir = Path.GetDirectoryName(dbPath);
            if (!string.IsNullOrEmpty(dbDir)) Directory.CreateDirectory(dbDir);

            if (user != "root")
            {
                RunCommand("chown", $"-R {user}:{user} \"{workingDir}\"");
                RunCommand("chown", $"-R {user}:{user} \"{storagePath}\"");
                if (!string.IsNullOrEmpty(dbDir)) RunCommand("chown", $"-R {user}:{user} \"{dbDir}\"");
            }

            SecureDeployedCertificates(workingDir);
            InstallTrustedCaCertificate(workingDir);
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"Warning preparing directories: {ex.Message}");
            Console.ResetColor();
        }

        // Generate systemd unit file content (LF line endings for Linux systemd)
        var unitContent = string.Join("\n", new[]
        {
            "[Unit]",
            $"Description={DefaultServiceDescription}",
            "After=network.target",
            "",
            "[Service]",
            "Type=simple",
            $"User={user}",
            $"WorkingDirectory={workingDir}",
            $"ExecStart={execStart}",
            "Restart=always",
            "RestartSec=5",
            "KillSignal=SIGINT",
            $"SyslogIdentifier={serviceName}",
            "Environment=ASPNETCORE_ENVIRONMENT=Production",
            "Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false",
            $"Environment=Storage__BasePath={storagePath}",
            $"Environment=Storage__DatabasePath={dbPath}",
            "",
            "[Install]",
            "WantedBy=multi-user.target",
            ""
        });

        try
        {
            await File.WriteAllTextAsync(serviceFile, unitContent, Encoding.UTF8);
            RunCommand("chmod", $"644 {serviceFile}");
            Console.WriteLine($"Wrote systemd unit to: {serviceFile}");

            var (reloadCode, _, reloadErr) = RunCommand("systemctl", "daemon-reload");
            if (reloadCode != 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error reloading systemd: {reloadErr}");
                Console.ResetColor();
                return 1;
            }

            var (enableCode, _, enableErr) = RunCommand("systemctl", $"enable {serviceName}.service");
            if (enableCode != 0)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"Warning enabling service: {enableErr}");
                Console.ResetColor();
            }

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\n[SUCCESS] '{serviceName}.service' successfully installed and registered!");
            Console.ResetColor();
            Console.WriteLine("\nManagement Commands:");
            Console.WriteLine($"  Start:         sudo MediaStorage.Api start");
            Console.WriteLine($"  Stop:          sudo MediaStorage.Api stop");
            Console.WriteLine($"  Status:        MediaStorage.Api status");
            Console.WriteLine($"  Autostart on:  sudo MediaStorage.Api autostart on");
            Console.WriteLine($"  Autostart off: sudo MediaStorage.Api autostart off");
            Console.WriteLine($"  Uninstall:     sudo MediaStorage.Api uninstall [--purge]");
            return 0;
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Error installing service: {ex.Message}");
            Console.ResetColor();
            return 1;
        }
    }

    private static int HandleStart(string[] args)
    {
        if (!OperatingSystem.IsLinux())
        {
            Console.WriteLine("Note: 'start' command is designed for Linux systemd services.");
            return 1;
        }

        var serviceName = ResolveServiceName(args);
        Console.WriteLine($"Starting {serviceName}.service...");
        var (code, stdout, stderr) = RunCommand("systemctl", $"start {serviceName}.service");

        if (code == 0)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Service '{serviceName}' started successfully.");
            Console.ResetColor();
            return 0;
        }

        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Failed to start '{serviceName}': {(string.IsNullOrWhiteSpace(stderr) ? stdout : stderr)}");
        Console.ResetColor();
        return code;
    }

    private static int HandleStop(string[] args)
    {
        if (!OperatingSystem.IsLinux())
        {
            Console.WriteLine("Note: 'stop' command is designed for Linux systemd services.");
            return 1;
        }

        var serviceName = ResolveServiceName(args);
        Console.WriteLine($"Stopping {serviceName}.service...");
        var (code, stdout, stderr) = RunCommand("systemctl", $"stop {serviceName}.service");

        if (code == 0)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Service '{serviceName}' stopped successfully.");
            Console.ResetColor();
            return 0;
        }

        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Failed to stop '{serviceName}': {(string.IsNullOrWhiteSpace(stderr) ? stdout : stderr)}");
        Console.ResetColor();
        return code;
    }

    private static async Task<int> HandleStatusAsync(string[] args, IConfiguration configuration)
    {
        var serviceName = ResolveServiceName(args);
        Console.WriteLine("=================================================");
        Console.WriteLine($"Media Storage - Status: {serviceName}");
        Console.WriteLine("=================================================");

        if (OperatingSystem.IsLinux())
        {
            var (activeCode, activeOut, _) = RunCommand("systemctl", $"is-active {serviceName}.service");
            var isActive = activeCode == 0 && activeOut.Trim() == "active";

            Console.Write("Systemd Service State: ");
            if (isActive)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("ACTIVE (Running)");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(string.IsNullOrWhiteSpace(activeOut) ? "INACTIVE / STOPPED" : activeOut.Trim().ToUpperInvariant());
            }
            Console.ResetColor();

            var (enabledCode, enabledOut, _) = RunCommand("systemctl", $"is-enabled {serviceName}.service");
            var isEnabled = enabledCode == 0 && enabledOut.Trim() == "enabled";
            Console.WriteLine($"Autostart on Boot:     {(isEnabled ? "ENABLED" : "DISABLED")}");

            Console.WriteLine("\nRecent Service Logs:");
            var (_, statusOut, _) = RunCommand("systemctl", $"status {serviceName}.service --no-pager -n 5");
            Console.WriteLine(string.IsNullOrWhiteSpace(statusOut) ? "No logs available." : statusOut.Trim());
        }

        // Test Health Endpoint
        Console.WriteLine("\nService API & Web UI Probe:");
        var httpsUrl = configuration["Kestrel:Endpoints:Https:Url"];
        var httpUrl = configuration["ASPNETCORE_URLS"] ?? configuration["Kestrel:Endpoints:Http:Url"] ?? "http://localhost:5000";
        var rawUri = !string.IsNullOrWhiteSpace(httpsUrl)
            ? httpsUrl
            : (httpUrl.Split(';').FirstOrDefault() ?? "http://localhost:5000");
        var baseUri = rawUri.Replace("://0.0.0.0:", "://localhost:").Replace("://*:", "://localhost:").Replace("://+:", "://localhost:");
        var healthUri = $"{baseUri.TrimEnd('/')}/health";

        try
        {
            using var handler = CreateHealthCheckHandler();
            using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(3) };
            var response = await http.GetAsync(healthUri);
            if (response.IsSuccessStatusCode)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[ONLINE] Health Check probe to {healthUri} succeeded (HTTP {(int)response.StatusCode}).");
                Console.ResetColor();
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"[WARNING] Health Check probe to {healthUri} returned HTTP {(int)response.StatusCode}.");
                Console.ResetColor();
            }
        }
        catch
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"[OFFLINE] Endpoint {healthUri} is not currently responding (service may be stopped or initializing).");
            Console.ResetColor();
        }

        return 0;
    }

    private static int HandleAutostart(string[] args)
    {
        if (!OperatingSystem.IsLinux())
        {
            Console.WriteLine("Note: autostart configuration is designed for Linux systemd services.");
            return 1;
        }

        if (!IsRootUser())
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: Root/sudo privileges required to configure systemd service autostart.");
            Console.ResetColor();
            return 1;
        }

        var serviceName = ResolveServiceName(args);
        var stateArg = args.Length > 1 ? args[1].ToLowerInvariant() : "";
        if (stateArg == "service" && args.Length > 2)
        {
            stateArg = args[2].ToLowerInvariant();
        }

        if (stateArg is "on" or "enable" or "1" or "true")
        {
            var (code, _, err) = RunCommand("systemctl", $"enable {serviceName}.service");
            if (code == 0)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"Autostart ENABLED: '{serviceName}.service' will start automatically on boot.");
                Console.ResetColor();
                return 0;
            }
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Failed to enable autostart: {err}");
            Console.ResetColor();
            return code;
        }
        else if (stateArg is "off" or "disable" or "0" or "false")
        {
            var (code, _, err) = RunCommand("systemctl", $"disable {serviceName}.service");
            if (code == 0)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"Autostart DISABLED: '{serviceName}.service' will NOT start automatically on boot.");
                Console.ResetColor();
                return 0;
            }
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Failed to disable autostart: {err}");
            Console.ResetColor();
            return code;
        }
        else
        {
            Console.WriteLine("Usage: MediaStorage.Api autostart <on|off>");
            return 1;
        }
    }

    private static async Task<int> HandleUninstallAsync(string[] args, IConfiguration configuration)
    {
        Console.WriteLine("=================================================");
        Console.WriteLine("Media Storage - Service Uninstall");
        Console.WriteLine("=================================================");

        if (!OperatingSystem.IsLinux())
        {
            Console.WriteLine("Note: systemctl service uninstall is designed for Linux systems with systemd.");
            return 1;
        }

        if (!IsRootUser())
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: Root/sudo privileges required to uninstall systemd services.");
            Console.ResetColor();
            return 1;
        }

        var serviceName = ResolveServiceName(args);
        var purgeData = args.Any(a => a.Equals("--purge", StringComparison.OrdinalIgnoreCase) || a.Equals("--purge-data", StringComparison.OrdinalIgnoreCase));

        Console.WriteLine($"Stopping {serviceName}.service if running...");
        RunCommand("systemctl", $"stop {serviceName}.service");

        Console.WriteLine($"Disabling {serviceName}.service...");
        RunCommand("systemctl", $"disable {serviceName}.service");

        // Remove service unit file
        var unitPaths = new[]
        {
            $"/etc/systemd/system/{serviceName}.service",
            "/etc/systemd/system/mediastorage-api.service"
        };

        foreach (var path in unitPaths)
        {
            if (File.Exists(path))
            {
                try
                {
                    File.Delete(path);
                    Console.WriteLine($"Removed service unit: {path}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Warning removing unit file {path}: {ex.Message}");
                }
            }
        }

        RunCommand("systemctl", "daemon-reload");
        RunCommand("systemctl", "reset-failed");

        UninstallTrustedCaCertificate();

        if (purgeData)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Data purge requested (--purge)...");
            Console.ResetColor();

            var storagePath = GetArgValue(args, "--storage");
            if (string.IsNullOrWhiteSpace(storagePath)) storagePath = configuration["Storage:BasePath"] ?? DefaultStoragePath;

            var dbPath = GetArgValue(args, "--db");
            if (string.IsNullOrWhiteSpace(dbPath)) dbPath = configuration["Storage:DatabasePath"] ?? DefaultDbPath;

            if (Directory.Exists(storagePath))
            {
                try
                {
                    Directory.Delete(storagePath, recursive: true);
                    Console.WriteLine($"Purged storage directory: {storagePath}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Warning deleting {storagePath}: {ex.Message}");
                }
            }

            if (File.Exists(dbPath))
            {
                try
                {
                    File.Delete(dbPath);
                    var wal = $"{dbPath}-wal";
                    var shm = $"{dbPath}-shm";
                    if (File.Exists(wal)) File.Delete(wal);
                    if (File.Exists(shm)) File.Delete(shm);
                    Console.WriteLine($"Purged database file: {dbPath}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Warning deleting {dbPath}: {ex.Message}");
                }
            }

            // Also check default /var/data/mediastorage
            if (Directory.Exists("/var/data/mediastorage"))
            {
                try
                {
                    Directory.Delete("/var/data/mediastorage", recursive: true);
                    Console.WriteLine("Purged /var/data/mediastorage");
                }
                catch { }
            }
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("User data and database preserved. (Run with '--purge' if you wish to remove all stored data).");
            Console.ResetColor();
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\n[SUCCESS] Service '{serviceName}' uninstalled successfully.");
        Console.ResetColor();
        return 0;
    }

    private static async Task<int> HandleCheckUpdateAsync(IConfiguration configuration)
    {
        Console.WriteLine("=================================================");
        Console.WriteLine("Media Storage - Velopack Update Check");
        Console.WriteLine("=================================================");

        var repoUrl = configuration["Velopack:GitHubRepoUrl"] ?? "https://github.com/eragonwien/media-storage";
        Console.WriteLine($"Source: {repoUrl}");

        var updateService = new VelopackUpdateService(NullLogger<VelopackUpdateService>.Instance, configuration);
        var result = await updateService.CheckForUpdatesAsync();

        if (!string.IsNullOrEmpty(result.ErrorMessage))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[ERROR] Update check failed: {result.ErrorMessage}");
            Console.ResetColor();
            return 1;
        }

        Console.WriteLine($"Current Version: {result.CurrentVersion}");

        if (result.CurrentVersion == "development")
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Velopack is not running in packaged/installed mode (e.g., extracted AppImage, portable archive, or dev build).");
            Console.WriteLine("In-place Velopack updates require running as an installed Windows Setup package or directly via the Linux AppImage.");
            Console.ResetColor();
            return 0;
        }

        if (result.IsAvailable)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[UPDATE AVAILABLE] New version available: {result.NewVersion}");
            Console.ResetColor();
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("You are running the latest version.");
            Console.ResetColor();
        }

        return 0;
    }

    private static async Task<int> HandleUpdateAsync(string[] args, IConfiguration configuration)
    {
        Console.WriteLine("=================================================");
        Console.WriteLine("Media Storage - Backend Update");
        Console.WriteLine("=================================================");

        var updateService = new VelopackUpdateService(NullLogger<VelopackUpdateService>.Instance, configuration);
        var checkResult = await updateService.CheckForUpdatesAsync();
        if (checkResult.CurrentVersion != "development")
        {
            if (!string.IsNullOrEmpty(checkResult.ErrorMessage))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[ERROR] Update check failed: {checkResult.ErrorMessage}");
                Console.ResetColor();
                return 1;
            }

            if (!checkResult.IsAvailable)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"Already running the latest version ({checkResult.CurrentVersion}).");
                Console.ResetColor();
                return 0;
            }

            Console.WriteLine($"Updating from {checkResult.CurrentVersion} to {checkResult.NewVersion} via Velopack...");
            var applied = await updateService.DownloadAndApplyUpdateAsync();
            if (!applied)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[ERROR] Failed to apply Velopack update.");
                Console.ResetColor();
                return 1;
            }

            return 0;
        }

        if (!OperatingSystem.IsLinux())
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("In-place CLI updates outside Linux require a Velopack-installed package (MediaStorage.Api-win-x64-Setup.exe).");
            Console.ResetColor();
            return 1;
        }

        if (!IsRootUser())
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: Root/sudo privileges are required to update the Linux service.");
            Console.WriteLine("Please execute with: sudo ./MediaStorage.Api update");
            Console.ResetColor();
            return 1;
        }

        var rid = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.Arm64 => "linux-arm64",
            Architecture.X64 => "linux-x64",
            _ => null
        };

        if (rid is null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Unsupported Linux architecture: {RuntimeInformation.ProcessArchitecture}");
            Console.ResetColor();
            return 1;
        }

        var serviceName = ResolveServiceName(args);
        var force = args.Any(a => string.Equals(a, "--force", StringComparison.OrdinalIgnoreCase));
        var repoUrl = (configuration["Velopack:GitHubRepoUrl"] ?? "https://github.com/eragonwien/media-storage").TrimEnd('/');
        var installDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        var versionFilePath = Path.Combine(installDir, ".version");

        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("MediaStorage-Updater/1.0");

        string? latestVersion = null;
        try
        {
            var feedUrl = $"{repoUrl}/releases/latest/download/releases.{rid}.json";
            Console.WriteLine($"Checking latest release for {rid}...");
            var feedJson = await http.GetStringAsync(feedUrl);
            using var doc = JsonDocument.Parse(feedJson);
            if (doc.RootElement.TryGetProperty("Assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    if (asset.TryGetProperty("Version", out var verProp))
                    {
                        latestVersion = verProp.GetString();
                        break;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[ERROR] Failed to check latest release from GitHub: {ex.Message}");
            Console.ResetColor();
            return 1;
        }

        if (string.IsNullOrWhiteSpace(latestVersion))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("[ERROR] Could not determine latest version from Velopack release feed.");
            Console.ResetColor();
            return 1;
        }

        var currentVersion = File.Exists(versionFilePath) ? File.ReadAllText(versionFilePath).Trim() : "unknown";
        Console.WriteLine($"Current Version: {currentVersion}");
        Console.WriteLine($"Latest Version:  {latestVersion}");

        if (!force && string.Equals(currentVersion, latestVersion, StringComparison.OrdinalIgnoreCase))
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("You are already running the latest version. (Pass --force to reinstall anyway.)");
            Console.ResetColor();
            return 0;
        }

        var tempDir = Path.Combine(Path.GetTempPath(), $"mediastorage-update-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var appImageUrl = $"{repoUrl}/releases/latest/download/MediaStorage.Api-{rid}.AppImage";
            var appImagePath = Path.Combine(tempDir, $"MediaStorage.Api-{rid}.AppImage");

            Console.WriteLine($"Downloading {appImageUrl}...");
            using (var response = await http.GetAsync(appImageUrl, HttpCompletionOption.ResponseHeadersRead))
            {
                response.EnsureSuccessStatusCode();
                await using var fs = File.Create(appImagePath);
                await response.Content.CopyToAsync(fs);
            }

            var (chmodCode, _, chmodErr) = RunCommand("chmod", $"+x \"{appImagePath}\"");
            if (chmodCode != 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[ERROR] Failed to mark AppImage executable: {chmodErr}");
                Console.ResetColor();
                return 1;
            }

            Console.WriteLine("Extracting AppImage...");
            var (extractCode, _, extractErr) = RunCommand(appImagePath, "--appimage-extract", tempDir);
            var extractedBinDir = Path.Combine(tempDir, "squashfs-root", "usr", "bin");
            if (extractCode != 0 || !Directory.Exists(extractedBinDir))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[ERROR] Failed to extract AppImage: {extractErr}");
                Console.ResetColor();
                return 1;
            }

            var (unitExistsCode, _, _) = RunCommand("systemctl", $"cat {serviceName}.service");
            var hasSystemdUnit = unitExistsCode == 0;
            if (hasSystemdUnit)
            {
                Console.WriteLine($"Stopping systemd service '{serviceName}.service'...");
                RunCommand("systemctl", $"stop {serviceName}.service");
            }

            Console.WriteLine($"Installing updated binaries to {installDir}...");
            var (copyCode, _, copyErr) = RunCommand("cp", $"-rf --remove-destination \"{extractedBinDir}/.\" \"{installDir}/\"");
            if (copyCode != 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[ERROR] Failed to copy updated files: {copyErr}");
                Console.ResetColor();
                if (hasSystemdUnit)
                {
                    RunCommand("systemctl", $"start {serviceName}.service");
                }
                return 1;
            }

            RunCommand("chmod", $"+x \"{Path.Combine(installDir, "MediaStorage.Api")}\"");
            File.WriteAllText(versionFilePath, latestVersion);

            if (hasSystemdUnit)
            {
                Console.WriteLine($"Starting systemd service '{serviceName}.service'...");
                var (startCode, _, startErr) = RunCommand("systemctl", $"start {serviceName}.service");
                if (startCode != 0)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[ERROR] Updated binaries, but failed to start '{serviceName}.service': {startErr}");
                    Console.ResetColor();
                    return 1;
                }
            }

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\n[SUCCESS] MediaStorage.Api updated to {latestVersion}" + (hasSystemdUnit ? $" and '{serviceName}.service' restarted." : "."));
            Console.ResetColor();
            return 0;
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
            catch { }
        }
    }

    private static int HandleHelp()
    {
        Console.WriteLine("=================================================================");
        Console.WriteLine("Media Storage - Self-Hosted Media Synchronization & Management");
        Console.WriteLine("=================================================================");
        Console.WriteLine("\nUsage: MediaStorage.Api [command] [options]\n");
        Console.WriteLine("Service Management Commands (Linux):");
        Console.WriteLine("  install                 Register and enable program as a systemd service");
        Console.WriteLine("  uninstall [--purge]     Stop, disable, and remove systemd service");
        Console.WriteLine("  start                   Start the background service");
        Console.WriteLine("  stop                    Stop the background service");
        Console.WriteLine("  status                  Show current service and health check status");
        Console.WriteLine("  autostart <on|off>      Enable or disable autostart on system boot");
        Console.WriteLine("");
        Console.WriteLine("Update & Execution Commands:");
        Console.WriteLine("  check-update            Check for a newer release via Velopack (GitHub Releases)");
        Console.WriteLine("  update [--force]        Download latest release, update binaries, and restart service");
        Console.WriteLine("  run                     Start server directly in foreground (default)");
        Console.WriteLine("");
        Console.WriteLine("Options:");
        Console.WriteLine("  --storage <path>        Custom path for media file storage (default: /var/data/mediastorage/users)");
        Console.WriteLine("  --db <path>             Custom path for SQLite database (default: /var/data/mediastorage/db/mediastorage.db)");
        Console.WriteLine("  --user <name>           System user under which to run the service (default: mediastorage)");
        Console.WriteLine("  --service-name <name>   Custom systemd service name (default: mediastorage)");
        Console.WriteLine("  --force                 Force reinstall during 'update' even if already on latest version");
        Console.WriteLine("  --purge, --purge-data   Delete all media files and database upon uninstall");
        Console.WriteLine("  --help, -h              Display this help menu");
        Console.WriteLine("=================================================================");
        return 0;
    }

    private static (int exitCode, string stdout, string stderr) RunCommand(string command, string arguments, string? workingDirectory = null)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = command,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            if (!string.IsNullOrWhiteSpace(workingDirectory))
            {
                startInfo.WorkingDirectory = workingDirectory;
            }

            using var process = new Process { StartInfo = startInfo };
            process.Start();
            var stdout = process.StandardOutput.ReadToEnd();
            var stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();
            return (process.ExitCode, stdout, stderr);
        }
        catch (Exception ex)
        {
            return (-1, string.Empty, ex.Message);
        }
    }

    private static string? ResolveCertFilePath(string? workingDir, string fileName)
    {
        var baseCandidates = new[]
        {
            workingDir,
            AppContext.BaseDirectory,
            Directory.GetCurrentDirectory()
        };

        foreach (var dir in baseCandidates)
        {
            if (string.IsNullOrWhiteSpace(dir)) continue;
            var path = Path.Combine(dir, "certs", fileName);
            if (File.Exists(path)) return Path.GetFullPath(path);
        }

        return null;
    }

    private static void SecureDeployedCertificates(string workingDir)
    {
        var certsDir = Path.Combine(workingDir, "certs");
        if (!Directory.Exists(certsDir)) return;

        RunCommand("chmod", $"750 \"{certsDir}\"");
        var pfxPath = Path.Combine(certsDir, "server.pfx");
        if (File.Exists(pfxPath))
        {
            RunCommand("chmod", $"640 \"{pfxPath}\"");
        }
    }

    private static void InstallTrustedCaCertificate(string workingDir)
    {
        var caSource = ResolveCertFilePath(workingDir, "ca.crt");
        if (string.IsNullOrEmpty(caSource))
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Warning: Shared CA certificate (certs/ca.crt) not found; skipping OS trust store installation.");
            Console.ResetColor();
            return;
        }

        const string debianDir = "/usr/local/share/ca-certificates";
        const string rhelDir = "/etc/pki/ca-trust/source/anchors";

        string targetPath;
        string updateCmd;

        if (Directory.Exists(debianDir))
        {
            targetPath = Path.Combine(debianDir, "mediastorage-ca.crt");
            updateCmd = "update-ca-certificates";
        }
        else if (Directory.Exists(rhelDir))
        {
            targetPath = Path.Combine(rhelDir, "mediastorage-ca.crt");
            updateCmd = "update-ca-trust";
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Warning: Unsupported Linux CA trust directory; skipping OS trust store installation.");
            Console.ResetColor();
            return;
        }

        File.Copy(caSource, targetPath, overwrite: true);
        RunCommand("chmod", $"644 \"{targetPath}\"");
        var (code, _, err) = RunCommand(updateCmd, string.Empty);
        if (code == 0)
        {
            Console.WriteLine($"Installed trusted CA certificate: {targetPath}");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"Warning: Copied CA certificate to {targetPath}, but '{updateCmd}' failed: {err}");
            Console.ResetColor();
        }
    }

    private static void UninstallTrustedCaCertificate()
    {
        if (!OperatingSystem.IsLinux()) return;

        var targets = new (string Path, string UpdateCmd)[]
        {
            ("/usr/local/share/ca-certificates/mediastorage-ca.crt", "update-ca-certificates"),
            ("/etc/pki/ca-trust/source/anchors/mediastorage-ca.crt", "update-ca-trust")
        };

        foreach (var (path, updateCmd) in targets)
        {
            if (!File.Exists(path)) continue;
            try
            {
                File.Delete(path);
                RunCommand(updateCmd, string.Empty);
                Console.WriteLine($"Removed trusted CA certificate: {path}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning removing CA certificate {path}: {ex.Message}");
            }
        }
    }

    private static HttpClientHandler CreateHealthCheckHandler()
    {
        var handler = new HttpClientHandler();
        var caPath = ResolveCertFilePath(null, "ca.crt");
        if (string.IsNullOrEmpty(caPath)) return handler;

        handler.ServerCertificateCustomValidationCallback = (_, cert, _, sslPolicyErrors) =>
        {
            if (sslPolicyErrors == SslPolicyErrors.None) return true;
            if (cert is null) return false;

            try
            {
                using var caCert = X509CertificateLoader.LoadCertificateFromFile(caPath);
                using var serverCert = new X509Certificate2(cert);
                using var chain = new X509Chain();
                chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
                chain.ChainPolicy.CustomTrustStore.Add(caCert);
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                return chain.Build(serverCert);
            }
            catch
            {
                return false;
            }
        };

        return handler;
    }
}
