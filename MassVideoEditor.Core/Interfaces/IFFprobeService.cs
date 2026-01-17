using MassVideoEditor.Core.Models;

namespace MassVideoEditor.Core.Interfaces;

public interface IFFprobeService
{
    /// <summary>
    /// Asynchronously extracts metadata from a video file.
    /// </summary>
    /// <param name="filePath">The path to the video file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A VideoMetadata object.</returns>
    Task<VideoMetadata> GetMetadataAsync(string filePath, CancellationToken cancellationToken = default);
}
