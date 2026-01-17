using System.Text.Json.Serialization;

namespace MassVideoEditor.Core.Models;

/// <summary>
/// Base class for all editing operations in a pipeline.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(CutOperation), "cut")]
[JsonDerivedType(typeof(ImageOverlayOperation), "imageOverlay")]
[JsonDerivedType(typeof(PipOperation), "pip")]
[JsonDerivedType(typeof(TextWatermarkOperation), "textWatermark")]
public abstract class EditOperation
{
    /// <summary>
    /// Validates the operation's parameters.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if parameters are invalid.</exception>
    public abstract void Validate();
}
