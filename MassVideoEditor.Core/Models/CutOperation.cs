namespace MassVideoEditor.Core.Models;

/// <summary>
/// Defines a video cutting operation into segments.
/// </summary>
public class CutOperation : EditOperation
{
    public double SegmentDurationSeconds { get; set; } = 10.0;

    public override void Validate()
    {
        if (SegmentDurationSeconds <= 0)
        {
            throw new InvalidOperationException("A duração do segmento deve ser maior que zero.");
        }
    }
}
