using System.Collections.Generic;

namespace Termorai.Dtos.Reviews;

public record ReviewTaskDetailDto(
    ReviewTaskDto Task,
    IReadOnlyList<ReviewCommentDto> Comments,
    IReadOnlyList<ReviewStateChangeDto> History
);
