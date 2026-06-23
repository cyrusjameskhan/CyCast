using System.Diagnostics;
using System.IO;
using System.Text;

namespace CyCast;

public sealed class UxPlayProcessService : IDisposable
{
    private Process? _process;
    private readonly StringBuilder _logBuffer = new();
    private readonly object _logLock = new();
    private StreamWriter? _logFile;

    public event EventHandler? StatusChanged;
    public event EventHandler<string>? LogLineReceived;

    public bool IsRunning => _process is { HasExited: false };

    public void Start(string serverName)
    {
        if (IsRunning)
        {
            return;
        }

        if (!File.Exists(AppPaths.UxPlayExecutable))
        {
            throw new FileNotFoundException(
                "uxplay-server.exe was not found next to the app. Rebuild with windows/build-app.ps1.",
                AppPaths.UxPlayExecutable);
        }

        var arguments = BuildArguments(serverName);
        var startInfo = new ProcessStartInfo
        {
            FileName = AppPaths.UxPlayExecutable,
            Arguments = arguments,
            WorkingDirectory = AppPaths.AppDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        ApplyRuntimeEnvironment(startInfo);
        OpenLogFile();

        _process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        _process.OutputDataReceived += OnDataReceived;
        _process.ErrorDataReceived += OnDataReceived;
        _process.Exited += (_, _) => StatusChanged?.Invoke(this, EventArgs.Empty);

        LogLine($"Starting: uxplay-server.exe {arguments}");

        if (!StartHiddenProcess(_process))
        {
            throw new InvalidOperationException("Failed to start uxplay-server.exe.");
        }

        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    private static void ApplyRuntimeEnvironment(ProcessStartInfo startInfo)
    {
        var msysBin = AppPaths.ResolveMsys2Bin();
        if (!string.IsNullOrEmpty(msysBin))
        {
            var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            startInfo.Environment["PATH"] = msysBin + Path.PathSeparator + path;
        }

        var msysRoot = AppPaths.ResolveMsys2Root();
        if (string.IsNullOrEmpty(msysRoot))
        {
            return;
        }

        var pluginPath = Path.Combine(msysRoot, "lib", "gstreamer-1.0");
        var pluginScanner = Path.Combine(msysRoot, "libexec", "gstreamer-1.0", "gst-plugin-scanner.exe");
        var caBundle = Path.Combine(msysRoot, "etc", "ssl", "certs", "ca-bundle.crt");

        if (Directory.Exists(pluginPath))
        {
            startInfo.Environment["GST_PLUGIN_SYSTEM_PATH_1_0"] = pluginPath;
        }

        if (File.Exists(pluginScanner))
        {
            startInfo.Environment["GST_PLUGIN_SCANNER"] = pluginScanner;
        }

        if (File.Exists(caBundle))
        {
            startInfo.Environment["SSL_CERT_FILE"] = caBundle;
            startInfo.Environment["CURL_CA_BUNDLE"] = caBundle;
        }
    }

    private void OpenLogFile()
    {
        Directory.CreateDirectory(AppPaths.DataDirectory);
        _logFile?.Dispose();
        _logFile = new StreamWriter(AppPaths.ServerLogFile, append: false, Encoding.UTF8)
        {
            AutoFlush = true,
        };
    }

    private static bool StartHiddenProcess(Process process)
    {
        try
        {
            return process.Start();
        }
        catch
        {
            return false;
        }
    }

    public void Stop()
    {
        if (_process is null)
        {
            return;
        }

        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
                _process.WaitForExit(5000);
            }
        }
        catch
        {
            // Best effort shutdown.
        }
        finally
        {
            _process.Dispose();
            _process = null;
            _logFile?.Dispose();
            _logFile = null;
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private static string BuildArguments(string serverName)
    {
        var settings = SettingsStore.Current;
        var args = new List<string> { "-hls" };
        if (settings.HlsPlayerVersion == 2)
        {
            args.Add("2");
        }

        args.Add("-vs");
        args.Add("d3d12videosink");

        var trimmed = serverName.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            args.Add("-n");
            args.Add($"\"{trimmed.Replace("\"", "\\\"")}\"");
        }

        args.Add("-nh");
        return string.Join(' ', args);
    }

    private void OnDataReceived(object sender, DataReceivedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Data))
        {
            return;
        }

        LogLine(e.Data);
    }

    private void LogLine(string line)
    {
        lock (_logLock)
        {
            _logBuffer.AppendLine(line);
            if (_logBuffer.Length > 12000)
            {
                _logBuffer.Remove(0, _logBuffer.Length - 8000);
            }
        }

        try
        {
            _logFile?.WriteLine(line);
        }
        catch
        {
            // Ignore log file failures.
        }

        LogLineReceived?.Invoke(this, line);
    }

    public void Dispose()
    {
        Stop();
    }
}
