namespace Termorai.Enums;

public enum FieldReviewStatus
{
    Unreviewed = 1,
    Confirmed = 2,
    Corrected = 3,
    Rejected = 4,

    /// <summary>The model found no evidence for the field; nothing is guessed.</summary>
    NotFound = 5
}
