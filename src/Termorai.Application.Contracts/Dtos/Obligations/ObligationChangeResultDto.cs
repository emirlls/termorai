namespace Termorai.Dtos.Obligations;

/// <summary>The obligation after an accepted change; none when the change removed it.</summary>
public record ObligationChangeResultDto(bool Removed, ObligationDto? Obligation);
