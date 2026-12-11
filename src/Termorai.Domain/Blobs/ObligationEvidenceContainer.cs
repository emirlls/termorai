using Termorai.Constants;
using Volo.Abp.BlobStoring;

namespace Termorai.Blobs;

/// <summary>Files that show an obligation was met: a sent notice, a receipt, a report.</summary>
[BlobContainerName(ObligationConstants.EvidenceContainerName)]
public class ObligationEvidenceContainer
{
}
