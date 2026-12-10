using Termorai.Dtos.Audit;
using Termorai.Entities.Audit;
using Termorai.Identity;
using Volo.Abp.DependencyInjection;

namespace Termorai.Profiles.Audit;

public class AuditMapper : ITransientDependency
{
    public AuditEntryDto ToDto(ContractAuditEntry entry, UserSummary? actor)
    {
        return new AuditEntryDto(
            entry.Id,
            entry.ActorUserId,
            actor?.UserName,
            entry.Action,
            entry.CollectionId,
            entry.DocumentId,
            entry.TargetId,
            entry.Details,
            entry.OccurredAt
        );
    }
}
