namespace MassVideoEditor.Core.Models;

/// <summary>
/// Represents metadata extracted from a video file using FFprobe.
/// </summary>
public class VideoMetadata
{
    public string FilePath { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double Fps { get; set; }
    public string VideoCodec { get; set; } = string.Empty;
    public string AudioCodec { get; set; } = string.Empty;
}
