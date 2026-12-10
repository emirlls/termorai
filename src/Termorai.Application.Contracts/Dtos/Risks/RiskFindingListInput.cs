using Termorai.Dtos.Common;
using Termorai.Enums;

namespace Termorai.Dtos.Risks;

public class RiskFindingListInput : PagedListInput
{
    public RiskFindingStatus? Status { get; set; }
    public RiskSeverity? MinSeverity { get; set; }
    public bool AssignedToMe { get; set; }
}
