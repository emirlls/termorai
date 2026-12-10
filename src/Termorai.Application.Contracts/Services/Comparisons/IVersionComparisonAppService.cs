using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Comparisons;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Comparisons;

public interface IVersionComparisonAppService : IApplicationService
{
    Task<VersionComparisonDto> CompareAsync(Guid documentId, VersionComparisonInput input, CancellationToken cancellationToken = default);

    /// <summary>Marks one change as reviewed; the mark is kept with the change key.</summary>
    Task MarkReviewedAsync(Guid documentId, ChangeReviewCreateDto input, CancellationToken cancellationToken = default);
}
