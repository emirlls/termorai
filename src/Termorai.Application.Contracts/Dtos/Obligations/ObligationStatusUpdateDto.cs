using Termorai.Enums;

namespace Termorai.Dtos.Obligations;

/// <summary>Completed, Dismissed, or Open to reopen.</summary>
public record ObligationStatusUpdateDto(ObligationStatus Status, string? Note);
