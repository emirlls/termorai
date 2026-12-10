using System;
using Termorai.Dtos.Common;
using Termorai.Enums;

namespace Termorai.Dtos.Reviews;

public class ReviewTaskListInput : PagedListInput
{
    public ReviewTaskStatus? Status { get; set; }
    public bool AssignedToMe { get; set; }
    public Guid? DocumentId { get; set; }
}
