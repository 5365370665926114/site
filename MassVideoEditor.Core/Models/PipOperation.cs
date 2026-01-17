using MassVideoEditor.Core.Enums;

namespace MassVideoEditor.Core.Models;

/// <summary>
/// Defines a Picture-in-Picture (video overlay) operation.
/// </summary>
public class PipOperation : EditOperation
{
    public string OverlayVideoPath { get; set; } = string.Empty;
    public Position Position { get; set; } = Position.TopRight;
    public int CustomX { get; set; } = 10;
    public int CustomY { get; set; } = 10;
    public double ScalePercent { get; set; } = 25.0; // Percentage of main video width
    public double StartTimeSeconds { get; set; } = 0.0;
    public bool MixAudio { get; set; } = false;
    public double OverlayAudioVolume { get; set; } = 0.5; // 0.0 to 1.0

    public override void Validate()
    {
        if (string.IsNullOrWhiteSpace(OverlayVideoPath) || !File.Exists(OverlayVideoPath))
        {
            throw new InvalidOperationException($"O caminho do vídeo de overlay (PiP) é inválido ou o arquivo não existe: {OverlayVideoPath}");
        }
        if (ScalePercent <= 0 || ScalePercent > 100)
        {
            throw new InvalidOperationException("A escala do vídeo PiP deve estar entre 0 e 100%.");
        }
        if (StartTimeSeconds < 0)
        {
            throw new InvalidOperationException("O tempo de início do PiP não pode ser negativo.");
        }
        if (OverlayAudioVolume < 0 || OverlayAudioVolume > 1)
        {
            throw new InvalidOperationException("O volume do áudio do overlay deve estar entre 0.0 e 1.0.");
        }
    }
}
