using System.Collections.Generic;
using Termorai.Dtos.Obligations;
using Termorai.Enums;

namespace Termorai.Dtos.Dashboard;

public record DashboardDto(
    int TotalDocuments,
    IReadOnlyDictionary<DocumentStatus, int> DocumentsByStatus,
    IReadOnlyDictionary<RiskSeverity, int> OpenFindingsBySeverity,
    IReadOnlyList<UpcomingContractDto> UpcomingExpirations,
    long MyOpenReviewTasks,
    long OverdueObligations,
    IReadOnlyList<ObligationDto> UpcomingObligations,
    long PendingObligationSuggestions,
    long PendingObligationChanges
);
