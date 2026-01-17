using MassVideoEditor.Core.Enums;

namespace MassVideoEditor.Core.Models;

/// <summary>
/// Defines a text watermark operation.
/// </summary>
public class TextWatermarkOperation : EditOperation
{
    public string Text { get; set; } = string.Empty;
    public string FontName { get; set; } = "Arial"; // Default font
    public string FontColor { get; set; } = "white@0.8"; // RRGGBB or color name with alpha
    public int FontSize { get; set; } = 24;
    public Position Position { get; set; } = Position.BottomLeft;
    public int CustomX { get; set; } = 10;
    public int CustomY { get; set; } = 10;
    public double StartTimeSeconds { get; set; } = 0.0;
    public double EndTimeSeconds { get; set; } = -1; // -1 means until the end

    public override void Validate()
    {
        if (string.IsNullOrWhiteSpace(Text))
        {
            throw new InvalidOperationException("O texto do watermark não pode estar vazio.");
        }
        if (FontSize <= 0)
        {
            throw new InvalidOperationException("O tamanho da fonte deve ser maior que zero.");
        }
        if (StartTimeSeconds < 0)
        {
            throw new InvalidOperationException("O tempo de início do texto não pode ser negativo.");
        }
        if (EndTimeSeconds != -1 && EndTimeSeconds <= StartTimeSeconds)
        {
            throw new InvalidOperationException("O tempo de fim do texto deve ser maior que o tempo de início.");
        }
    }
}
