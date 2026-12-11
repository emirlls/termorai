using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Documents;
using Termorai.Entities.Obligations;
using Termorai.Enums;
using Termorai.Models.Obligations;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Obligations;
using Termorai.Repositories.Workspaces;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace Termorai.Access;

/// <summary>Decides which obligations a user sees (<see cref="ObligationVisibility"/>); anything else is "not found".</summary>
public class ObligationAccessResolver : ITransientDependency
{
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly IObligationRepository _obligationRepository;
    private readonly IContractDocumentRepository _contractDocumentRepository;

    public ObligationAccessResolver(
        CollectionAccessResolver collectionAccessResolver,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        IObligationRepository obligationRepository,
        IContractDocumentRepository contractDocumentRepository
    )
    {
        _collectionAccessResolver = collectionAccessResolver;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _obligationRepository = obligationRepository;
        _contractDocumentRepository = contractDocumentRepository;
    }

    public async Task<ObligationVisibility> GetVisibilityAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var scope = await _collectionAccessResolver.GetScopeAsync(userId, cancellationToken);
        var membership = await _workspaceMembershipRepository.FindByUserIdAsync(userId, cancellationToken);
        var managed = membership is { Role: WorkspaceRole.DepartmentManager, DepartmentId: { } department } ? department : (Guid?)null;
        return new ObligationVisibility(scope, userId, managed);
    }

    /// <summary>A visible obligation of a non-archived document with that document.</summary>
    public async Task<(Obligation Obligation, ContractDocument Document, ObligationVisibility Visibility)> GetObligationAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        var visibility = await GetVisibilityAsync(userId, cancellationToken);
        var obligation = await _obligationRepository.FindAsync(id, cancellationToken: cancellationToken);
        var document = obligation is null ? null : await _contractDocumentRepository.FindAsync(obligation.DocumentId, cancellationToken: cancellationToken);
        if (obligation is null || document is null || !visibility.Allows(document, obligation))
        {
            throw new BusinessException(ExceptionCodes.Obligation.NotFound);
        }

        document.EnsureNotArchived();
        return (obligation, document, visibility);
    }
}
