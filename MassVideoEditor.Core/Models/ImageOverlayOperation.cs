using MassVideoEditor.Core.Enums;

namespace MassVideoEditor.Core.Models;

/// <summary>
/// Defines an image overlay (watermark) operation.
/// </summary>
public class ImageOverlayOperation : EditOperation
{
    public string ImagePath { get; set; } = string.Empty;
    public Position Position { get; set; } = Position.BottomRight;
    public int CustomX { get; set; } = 10;
    public int CustomY { get; set; } = 10;
    public double ScalePercent { get; set; } = 15.0; // Percentage of video width
    public double Opacity { get; set; } = 1.0; // 0.0 to 1.0
    public double StartTimeSeconds { get; set; } = 0.0;
    public double EndTimeSeconds { get; set; } = -1; // -1 means until the end

    public override void Validate()
    {
        if (string.IsNullOrWhiteSpace(ImagePath) || !File.Exists(ImagePath))
        {
            throw new InvalidOperationException($"O caminho da imagem de overlay é inválido ou o arquivo não existe: {ImagePath}");
        }
        if (ScalePercent <= 0 || ScalePercent > 100)
        {
            throw new InvalidOperationException("A escala da imagem deve estar entre 0 e 100%.");
        }
        if (Opacity < 0 || Opacity > 1)
        {
            throw new InvalidOperationException("A opacidade deve estar entre 0.0 e 1.0.");
        }
        if (StartTimeSeconds < 0)
        {
            throw new InvalidOperationException("O tempo de início do overlay não pode ser negativo.");
        }
        if (EndTimeSeconds != -1 && EndTimeSeconds <= StartTimeSeconds)
        {
            throw new InvalidOperationException("O tempo de fim do overlay deve ser maior que o tempo de início.");
        }
    }
}
