using System;
using System.Collections.Generic;
using System.Linq;
using Termorai.Dtos.Obligations;
using Termorai.Entities.Obligations;
using Volo.Abp.DependencyInjection;

namespace Termorai.Profiles.Obligations;

public class ObligationMapper : ITransientDependency
{
    public ObligationDto ToDto(
        Obligation obligation,
        string? documentTitle,
        Guid? departmentId,
        DateOnly today,
        IEnumerable<ObligationEvidence>? evidence = null
    )
    {
        return new ObligationDto(
            obligation.Id,
            obligation.DocumentId,
            documentTitle,
            obligation.DocumentVersionId,
            obligation.Kind,
            obligation.Source,
            obligation.Title,
            obligation.Description,
            obligation.ScheduledDate,
            obligation.DueDate,
            obligation.DueDate.DayNumber - today.DayNumber,
            obligation.IsOverdue(today),
            obligation.BusinessDayRule,
            obligation.Anchor,
            obligation.OffsetValue,
            obligation.OffsetUnit,
            obligation.Recurrence,
            obligation.ReminderDaysBefore,
            obligation.Status,
            obligation.AssigneeUserIds,
            obligation.SourceFieldKeyList,
            obligation.IsHumanVerified,
            obligation.CompletedByUserId,
            obligation.CompletedAt,
            obligation.CompletionNote,
            obligation.CreationTime,
            departmentId,
            (evidence ?? []).Select(ToDto).ToList(),
            obligation.Category,
            obligation.Priority,
            obligation.ResponsibleParty,
            obligation.ProposalId,
            obligation.SourceExcerpt,
            obligation.SourceClauseNumber,
            obligation.SourcePageNumber,
            obligation.PendingChange is { } change
                ? new ObligationPendingChangeDto(change.Kind, change.ScheduledDate, obligation.PendingChangeDetectedAt!.Value)
                : null
        );
    }

    public ObligationEvidenceDto ToDto(ObligationEvidence evidence) =>
        new(evidence.Id, evidence.FileName, evidence.ContentType, evidence.Size, evidence.UploadedByUserId, evidence.CreationTime);
}
