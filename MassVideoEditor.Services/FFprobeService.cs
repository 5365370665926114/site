using MassVideoEditor.Core.Interfaces;
using MassVideoEditor.Core.Models;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace MassVideoEditor.Services;

public class FFprobeService : IFFprobeService
{
    private readonly ILogger<FFprobeService> _logger;
    private readonly string _ffprobePath;

    public FFprobeService(ILogger<FFprobeService> logger)
    {
        _logger = logger;
        _ffprobePath = FindExecutable("ffprobe.exe");
    }

    public async Task<VideoMetadata> GetMetadataAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var args = $"-v quiet -print_format json -show_format -show_streams \"{filePath}\"";
        _logger.LogDebug("Running FFprobe with args: {Args}", args);

        var processInfo = new ProcessStartInfo
        {
            FileName = _ffprobePath,
            Arguments = args,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = new Process { StartInfo = processInfo };
        var outputBuilder = new StringBuilder();

        process.OutputDataReceived += (s, e) =>
        {
            if (e.Data != null)
            {
                outputBuilder.AppendLine(e.Data);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            var error = await process.StandardError.ReadToEndAsync(cancellationToken);
            _logger.LogError(
                "FFprobe failed for {FilePath}. Exit code: {ExitCode}. Error: {Error}",
                filePath,
                process.ExitCode,
                error);
            throw new InvalidOperationException($"FFprobe failed to read metadata for {filePath}. Error: {error}");
        }

        var json = outputBuilder.ToString();
        var data = JsonSerializer.Deserialize<JsonElement>(json);

        var videoStream = data.GetProperty("streams").EnumerateArray()
            .FirstOrDefault(s => s.GetProperty("codec_type").GetString() == "video");
        var audioStream = data.GetProperty("streams").EnumerateArray()
            .FirstOrDefault(s => s.GetProperty("codec_type").GetString() == "audio");

        if (videoStream.ValueKind == JsonValueKind.Undefined)
        {
            throw new InvalidOperationException("No video stream found in the file.");
        }

        var durationStr = data.GetProperty("format").GetProperty("duration").GetString();
        var duration = TimeSpan.FromSeconds(double.Parse(durationStr ?? "0"));

        var width = videoStream.GetProperty("width").GetInt32();
        var height = videoStream.GetProperty("height").GetInt32();

        var fpsStr = videoStream.TryGetProperty("r_frame_rate", out var rFrameRate)
            ? rFrameRate.GetString()
            : "25/1";
        var fpsParts = fpsStr.Split('/');
        var fps = fpsParts.Length == 2
            ? double.Parse(fpsParts[0]) / double.Parse(fpsParts[1])
            : double.Parse(fpsParts[0]);

        var videoCodec = videoStream.GetProperty("codec_name").GetString() ?? "unknown";
        var audioCodec = audioStream.ValueKind != JsonValueKind.Undefined
            ? audioStream.GetProperty("codec_name").GetString()
            : "none";

        return new VideoMetadata
        {
            FilePath = filePath,
            Duration = duration,
            Width = width,
            Height = height,
            Fps = fps,
            VideoCodec = videoCodec,
            AudioCodec = audioCodec
        };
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
