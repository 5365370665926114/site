namespace MassVideoEditor.Core.Models;

/// <summary>
/// Represents a sequence of editing operations to be applied to videos.
/// This class is serializable to/from JSON.
/// </summary>
public class EditPipeline
{
    public List<EditOperation> Operations { get; set; } = new();

    // Optional global settings
    public bool PreferCopy { get; set; } = true;
    public string OutputCodec { get; set; } = "libx264";
    public string OutputAudioCodec { get; set; } = "aac";
}
