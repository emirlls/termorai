using System.Linq;
using Termorai.Dtos.Reviews;
using Termorai.Entities.Reviews;
using Volo.Abp.DependencyInjection;

namespace Termorai.Profiles.Reviews;

public class ReviewMapper : ITransientDependency
{
    public ReviewTaskDto ToDto(ReviewTask task, string? documentTitle)
    {
        return new ReviewTaskDto(
            task.Id,
            task.DocumentId,
            task.DocumentVersionId,
            task.CollectionId,
            documentTitle,
            task.Title,
            task.Status,
            task.AssigneeUserId,
            task.DueDate,
            task.CreationTime,
            task.CreatorId
        );
    }

    public ReviewTaskDetailDto ToDetailDto(ReviewTask task, string? documentTitle)
    {
        return new ReviewTaskDetailDto(
            ToDto(task, documentTitle),
            task.Comments.OrderBy(c => c.CreatedAt).Select(c => new ReviewCommentDto(c.Id, c.AuthorUserId, c.Text, c.CreatedAt)).ToList(),
            task.StateChanges
                .OrderBy(c => c.ChangedAt)
                .Select(c => new ReviewStateChangeDto(c.FromStatus, c.ToStatus, c.ChangedByUserId, c.Note, c.ChangedAt))
                .ToList()
        );
    }
}
