using MassVideoEditor.Core.Interfaces;
using MassVideoEditor.Core.Models;
using MassVideoEditor.Core.Enums;
using System.Text;

namespace MassVideoEditor.Services;

public class PipelineBuilder : IPipelineBuilder
{
    public string BuildCommand(string inputPath, string outputPath, VideoMetadata metadata, EditPipeline pipeline, bool isPreview = false)
    {
        var sb = new StringBuilder();
        sb.Append($"-i \"{inputPath}\"");

        var filterGraph = new List<string>();
        var streamMap = new List<string>();
        string lastVideoFilter = "0:v"; // Start with the main video stream
        string lastAudioFilter = "0:a"; // Start with the main audio stream

        // Handle Cut operation separately as it changes the fundamental input
        var cutOp = pipeline.Operations.OfType<CutOperation>().FirstOrDefault();
        if (cutOp != null)
        {
            // For cutting, we generate multiple commands. This builder will handle one segment.
            // The calling logic will iterate to create all segments.
            // This is a simplification. A true multi-output command is more complex.
            // We will handle the iteration outside the builder for clarity.
            // For now, let's assume this builder is called for ONE segment.
            // The calling code will provide the start/end time for the segment.
            // So, we will add -ss and -t to the main command, not filter_complex.
        }

        int inputIndex = 1; // Next input index for overlay files

        foreach (var op in pipeline.Operations)
        {
            if (op is ImageOverlayOperation imgOp)
            {
                sb.Append($" -i \"{imgOp.ImagePath}\"");
                var overlayFilter = BuildImageOverlayFilter(imgOp, metadata, $"[{inputIndex}:v]", lastVideoFilter);
                filterGraph.Add(overlayFilter);
                lastVideoFilter = $"[v_out_img{inputIndex}]"; // Name the output of this step
                inputIndex++;
            }
            else if (op is PipOperation pipOp)
            {
                sb.Append($" -i \"{pipOp.OverlayVideoPath}\"");
                var pipFilter = BuildPipFilter(
                    pipOp,
                    metadata,
                    $"[{inputIndex}:v]",
                    $"[{inputIndex}:a]",
                    lastVideoFilter,
                    lastAudioFilter);
                filterGraph.Add(pipFilter.Item1);
                lastVideoFilter = pipFilter.Item2;
                lastAudioFilter = pipFilter.Item3;
                inputIndex++;
            }
            else if (op is TextWatermarkOperation txtOp)
            {
                var textFilter = BuildTextWatermarkFilter(txtOp, metadata, lastVideoFilter);
                filterGraph.Add(textFilter);
                lastVideoFilter = "[v_out_txt]";
            }
        }

        if (filterGraph.Any())
        {
            sb.Append($" -filter_complex \"{string.Join("; ", filterGraph)}\"");
            streamMap.Add($"-map \"{lastVideoFilter}\"");
            if (pipeline.Operations.OfType<PipOperation>().Any(p => p.MixAudio))
            {
                streamMap.Add($"-map \"{lastAudioFilter}\"");
            }
            else
            {
                streamMap.Add("-map 0:a?");
            }
        }
        else
        {
            streamMap.Add("-map 0");
        }

        // Determine encoding parameters
        string codecArgs;
        if (pipeline.PreferCopy && metadata.VideoCodec == "h264" && metadata.AudioCodec == "aac" && !pipeline.Operations.Any(op => op is not CutOperation))
        {
            codecArgs = "-c:v copy -c:a copy";
        }
        else
        {
            codecArgs = $"-c:v {pipeline.OutputCodec} -preset fast -crf 23 -c:a {pipeline.OutputAudioCodec}";
        }

        sb.Append($" {string.Join(" ", streamMap)} {codecArgs} -y \"{outputPath}\"");

        return sb.ToString();
    }

    private string BuildImageOverlayFilter(ImageOverlayOperation op, VideoMetadata metadata, string overlayInput, string mainInput)
    {
        var (x, y) = GetCoordinates(
            op.Position,
            op.CustomX,
            op.CustomY,
            metadata.Width,
            metadata.Height,
            metadata.Width * op.ScalePercent / 100.0,
            metadata.Height * op.ScalePercent / 100.0);

        var scale = $"scale=iw*{op.ScalePercent / 100.0}:ih*{op.ScalePercent / 100.0}";
        var overlay = $"overlay={x}:{y}:format=auto,format=yuv420p";
        var enable = GetEnableFilter(op.StartTimeSeconds, op.EndTimeSeconds);

        return $"{overlayInput}{scale}[scaled_img];{mainInput}[scaled_img]{overlay}{enable}";
    }

    private (string, string, string) BuildPipFilter(
        PipOperation op,
        VideoMetadata metadata,
        string overlayVideoInput,
        string overlayAudioInput,
        string mainVideoInput,
        string mainAudioInput)
    {
        var (x, y) = GetCoordinates(
            op.Position,
            op.CustomX,
            op.CustomY,
            metadata.Width,
            metadata.Height,
            metadata.Width * op.ScalePercent / 100.0,
            metadata.Height * op.ScalePercent / 100.0);

        // Delay overlay video to start at the specified time
        var delayedOverlay = $"{overlayVideoInput}adelay={op.StartTimeSeconds * 1000}|{op.StartTimeSeconds * 1000}[delayed_vid];";
        // Scale the overlay
        var scaledOverlay = "[delayed_vid]scale=iw*0.25:ih*0.25[scaled_pip];"; // Example scale
        // Overlay the scaled video
        var overlayFilter = $"{mainVideoInput}[scaled_pip]overlay={x}:{y}:shortest=1[final_vid]";

        string finalVideoTag = "[final_vid]";
        string finalAudioTag = mainAudioInput;

        if (op.MixAudio)
        {
            // Mix audio streams
            var volumeFilter = $"{overlayAudioInput}volume={op.OverlayAudioVolume}[vol_audio];";
            var amixFilter = $"{mainAudioInput}[vol_audio]amix=inputs=2:duration=longest[final_audio]";
            finalAudioTag = "[final_audio]";
            return ($"{delayedOverlay}{scaledOverlay}{overlayFilter};{volumeFilter}{amixFilter}", finalVideoTag, finalAudioTag);
        }

        // Keep original audio
        return ($"{delayedOverlay}{scaledOverlay}{overlayFilter}", finalVideoTag, finalAudioTag);
    }

    private string BuildTextWatermarkFilter(TextWatermarkOperation op, VideoMetadata metadata, string mainInput)
    {
        var (x, y) = GetCoordinates(op.Position, op.CustomX, op.CustomY, metadata.Width, metadata.Height, 0, 0); // Size not needed for text position

        var fontFile = GetFontPath(op.FontName);
        var drawtextFilter = $"drawtext=text='{op.Text}':fontfile='{fontFile}':fontsize={op.FontSize}:fontcolor={op.FontColor}:x={x}:y={y}";
        var enable = GetEnableFilter(op.StartTimeSeconds, op.EndTimeSeconds);

        return $"{mainInput}{drawtextFilter}{enable}";
    }

    private (string, string) GetCoordinates(Position position, int customX, int customY, int videoW, int videoH, double overlayW, double overlayH)
    {
        return position switch
        {
            Position.TopLeft => ("10", "10"),
            Position.TopRight => ($"W-w-10", "10"),
            Position.BottomLeft => ("10", $"H-h-10"),
            Position.BottomRight => ($"W-w-10", $"H-h-10"),
            Position.Center => ("(W-w)/2", "(H-h)/2"),
            Position.Custom => (customX.ToString(), customY.ToString()),
            _ => ("10", "10")
        };
    }

    private string GetEnableFilter(double start, double end)
    {
        return end == -1 ? $":enable='between(t,{start},INF)'" : $":enable='between(t,{start},{end})'";
    }

    private string GetFontPath(string fontName)
    {
        // This is a simplified approach. A robust solution would query the Windows font registry.
        var commonFontPaths = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Fonts")
        };

        foreach (var path in commonFontPaths)
        {
            var potentialPath = Path.Combine(path, $"{fontName}.ttf");
            if (File.Exists(potentialPath)) return potentialPath;
        }
        // Fallback to a known system font if specific one not found
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts", "arial.ttf");
    }
}
