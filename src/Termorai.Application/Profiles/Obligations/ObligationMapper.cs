using System;
using Termorai.Dtos.Obligations;
using Termorai.Entities.Obligations;
using Volo.Abp.DependencyInjection;

namespace Termorai.Profiles.Obligations;

public class ObligationMapper : ITransientDependency
{
    public ObligationDto ToDto(Obligation obligation, string? documentTitle, Guid? departmentId, DateOnly today)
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
            obligation.DueDate,
            obligation.DueDate.DayNumber - today.DayNumber,
            obligation.IsOverdue(today),
            obligation.Recurrence,
            obligation.ReminderDaysBefore,
            obligation.Status,
            obligation.AssigneeUserId,
            obligation.SourceFieldKeyList,
            obligation.IsHumanVerified,
            obligation.CompletedByUserId,
            obligation.CompletedAt,
            obligation.CompletionNote,
            obligation.CreationTime,
            departmentId
        );
    }
}
