using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Blobs;
using Termorai.Constants;
using Termorai.Entities.Obligations;
using Termorai.Repositories.Obligations;
using Volo.Abp;
using Volo.Abp.BlobStoring;
using Volo.Abp.Domain.Services;
using Volo.Abp.Uow;

namespace Termorai.Managers.Obligations;

/// <summary>
/// Stores, serves and removes the evidence files of obligations. A new file is stored before its row and removed
/// again if the row fails; removed files are deleted only after the unit of work commits.
/// </summary>
public class ObligationEvidenceManager : DomainService
{
    private readonly IBlobContainer<ObligationEvidenceContainer> _blobContainer;
    private readonly IObligationEvidenceRepository _evidenceRepository;
    private readonly EvidenceFileProcessor _evidenceFileProcessor;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public ObligationEvidenceManager(
        IBlobContainer<ObligationEvidenceContainer> blobContainer,
        IObligationEvidenceRepository evidenceRepository,
        EvidenceFileProcessor evidenceFileProcessor,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        _blobContainer = blobContainer;
        _evidenceRepository = evidenceRepository;
        _evidenceFileProcessor = evidenceFileProcessor;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public async Task<ObligationEvidence> AddAsync(
        Obligation obligation,
        Guid userId,
        string? fileName,
        Stream content,
        long maxSizeInBytes,
        CancellationToken cancellationToken = default
    )
    {
        if (await _evidenceRepository.GetCountAsync(obligation.Id, cancellationToken) >= ObligationConstants.EvidenceMaxCount)
        {
            throw new BusinessException(ExceptionCodes.Obligation.EvidenceLimit)
                .WithData(ExceptionDataKeys.Max, ObligationConstants.EvidenceMaxCount);
        }

        var file = await _evidenceFileProcessor.ProcessAsync(fileName, content, maxSizeInBytes, cancellationToken);
        var blobName = GuidGenerator.Create().ToString("N");
        var evidence = new ObligationEvidence(GuidGenerator.Create(), obligation.TenantId!.Value, obligation.Id, obligation.DocumentId, userId,
            file.FileName, file.ContentType, file.Content.LongLength, blobName);

        await _blobContainer.SaveAsync(blobName, file.Content, overrideExisting: false, cancellationToken);
        try
        {
            await _evidenceRepository.InsertAsync(evidence, autoSave: true, cancellationToken);
        }
        catch
        {
            await _blobContainer.DeleteAsync(blobName, cancellationToken);
            throw;
        }

        return evidence;
    }

    public async Task<Stream> GetContentAsync(ObligationEvidence evidence, CancellationToken cancellationToken = default) =>
        await _blobContainer.GetAsync(evidence.BlobName, cancellationToken);

    public async Task DeleteAsync(ObligationEvidence evidence, CancellationToken cancellationToken = default)
    {
        await _evidenceRepository.DeleteAsync(evidence, autoSave: true, cancellationToken);
        DeleteBlobsAfterCommit([evidence.BlobName]);
    }

    /// <summary>Every evidence file of the obligations; their rows go with the obligations.</summary>
    public async Task DeleteByObligationsAsync(IReadOnlyCollection<Guid> obligationIds, CancellationToken cancellationToken = default)
    {
        var evidence = await _evidenceRepository.GetListByObligationsAsync(obligationIds, cancellationToken);
        await _evidenceRepository.DeleteManyAsync(evidence, autoSave: true, cancellationToken);
        DeleteBlobsAfterCommit(evidence.Select(e => e.BlobName).ToList());
    }

    public async Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        var evidence = await _evidenceRepository.GetListByDocumentAsync(documentId, cancellationToken);
        await _evidenceRepository.DeleteManyAsync(evidence, autoSave: true, cancellationToken);
        DeleteBlobsAfterCommit(evidence.Select(e => e.BlobName).ToList());
    }

    private void DeleteBlobsAfterCommit(IReadOnlyCollection<string> blobNames)
    {
        if (blobNames.Count == 0)
        {
            return;
        }

        async Task DeleteBlobsAsync()
        {
            foreach (var blobName in blobNames)
            {
                await _blobContainer.DeleteAsync(blobName);
            }
        }

        if (_unitOfWorkManager.Current is { } unitOfWork)
        {
            unitOfWork.OnCompleted(DeleteBlobsAsync);
            return;
        }

        DeleteBlobsAsync().GetAwaiter().GetResult();
    }
}
