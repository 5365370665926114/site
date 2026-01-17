using MassVideoEditor.Core.Models;

namespace MassVideoEditor.Core.Interfaces;

public interface IPipelineBuilder
{
    /// <summary>
    /// Builds the complete FFmpeg command-line arguments for a given video and pipeline.
    /// </summary>
    /// <param name="inputPath">The input video file path.</param>
    /// <param name="outputPath">The desired output video file path.</param>
    /// <param name="metadata">Metadata of the input video.</param>
    /// <param name="pipeline">The pipeline of operations to apply.</param>
    /// <param name="isPreview">If true, generates a command for a short preview.</param>
    /// <returns>The full command-line arguments string.</returns>
    string BuildCommand(string inputPath, string outputPath, VideoMetadata metadata, EditPipeline pipeline, bool isPreview = false);
}
