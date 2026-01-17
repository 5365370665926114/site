using MassVideoEditor.Core.Interfaces;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace MassVideoEditor.Services;

public class FFmpegRunner : IFFmpegRunner
{
    private readonly ILogger<FFmpegRunner> _logger;
    private readonly string _ffmpegPath;

    public FFmpegRunner(ILogger<FFmpegRunner> logger)
    {
        _logger = logger;
        _ffmpegPath = FindExecutable("ffmpeg.exe");
    }

    public async Task<int> RunAsync(string arguments, IProgress<FFmpegProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Iniciando FFmpeg com argumentos: {Args}", arguments);

        var processInfo = new ProcessStartInfo
        {
            FileName = _ffmpegPath,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true, // FFmpeg logs to stderr
            RedirectStandardOutput = true
        };

        using var process = new Process { StartInfo = processInfo };

        var progressRegex = new Regex(@"time=(\d{2}):(\d{2}):(\d{2}\.\d{2})");

        process.ErrorDataReceived += (sender, e) =>
        {
            if (e.Data == null) return;

            var match = progressRegex.Match(e.Data);
            if (match.Success)
            {
                var hours = int.Parse(match.Groups[1].Value);
                var minutes = int.Parse(match.Groups[2].Value);
                var seconds = double.Parse(match.Groups[3].Value);
                var currentTime = new TimeSpan(0, hours, minutes, (int)seconds, (int)((seconds % 1) * 1000));

                progress?.Report(new FFmpegProgress { CurrentTime = currentTime });
            }
            _logger.LogDebug("FFmpeg: {Line}", e.Data);
        };

        process.Start();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync(cancellationToken);

        _logger.LogInformation("FFmpeg finalizado com código de saída: {ExitCode}", process.ExitCode);
        return process.ExitCode;
    }

    private static string FindExecutable(string exeName)
    {
        var localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg", "bin", exeName);
        if (File.Exists(localPath))
        {
            return localPath;
        }

        var pathVar = Environment.GetEnvironmentVariable("PATH");
        if (pathVar != null)
        {
            foreach (var path in pathVar.Split(Path.PathSeparator))
            {
                var fullPath = Path.Combine(path, exeName);
                if (File.Exists(fullPath))
                {
                    return fullPath;
                }
            }
        }

        throw new FileNotFoundException(
            $"{exeName} não encontrado. Coloque-o em '.\\ffmpeg\\bin\\' ou adicione ao PATH do sistema.");
    }
}
