using System;
using Termorai.Enums;
using Volo.Abp.Application.Dtos;

namespace Termorai.Dtos.Obligations;

/// <summary>Without <see cref="Status"/>, the suggestions that wait for a decision (pending or flagged).</summary>
public class ObligationProposalListInput : PagedResultRequestDto
{
    public ObligationProposalStatus? Status { get; set; }
    public Guid? DocumentId { get; set; }
}
