namespace Termorai.Enums;

/// <summary>
/// How well the model says the value is supported by the text. A model self-assessment, not a calibrated probability.
/// </summary>
public enum ExtractionQuality
{
    Low = 1,
    Medium = 2,
    High = 3
}
