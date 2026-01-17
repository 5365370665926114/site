namespace MassVideoEditor.Core.Interfaces;

public interface IFFmpegRunner
{
    /// <summary>
    /// Runs an FFmpeg process with the given arguments.
    /// </summary>
    /// <param name="arguments">The command-line arguments for ffmpeg.exe.</param>
    /// <param name="progress">An IProgress object to report progress.</param>
    /// <param name="cancellationToken">Cancellation token to stop the process.</param>
    /// <returns>The process exit code.</returns>
    Task<int> RunAsync(string arguments, IProgress<FFmpegProgress>? progress = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents progress data from an FFmpeg process.
/// </summary>
public class FFmpegProgress
{
    public TimeSpan CurrentTime { get; set; }
    public double Speed { get; set; }
    public long Bitrate { get; set; }
}
