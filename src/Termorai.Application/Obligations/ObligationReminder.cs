using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Termorai.Constants;
using Termorai.Entities.Obligations;
using Termorai.Enums;
using Termorai.LiveUpdates;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Obligations;
using Termorai.Repositories.Workspaces;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Timing;

namespace Termorai.Obligations;

/// <summary>
/// Reminds of the open obligations of the current workspace once per due date: "due soon" inside the lead time and
/// "overdue" after it. Every assignee is reminded, or the document owner when nobody is assigned; someone who left
/// the workspace is not. A failed mail is logged and does not stop the in-app notification or the other reminders.
/// </summary>
public class ObligationReminder : ITransientDependency
{
    private readonly IObligationRepository _obligationRepository;
    private readonly IContractDocumentRepository _contractDocumentRepository;
    private readonly IWorkspaceMembershipRepository _workspaceMembershipRepository;
    private readonly ILocalEventBus _localEventBus;
    private readonly IObligationReminderMailer _mailer;
    private readonly IClock _clock;

    public ILogger<ObligationReminder> Logger { get; set; } = NullLogger<ObligationReminder>.Instance;

    public ObligationReminder(
        IObligationRepository obligationRepository,
        IContractDocumentRepository contractDocumentRepository,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        ILocalEventBus localEventBus,
        IObligationReminderMailer mailer,
        IClock clock
    )
    {
        _obligationRepository = obligationRepository;
        _contractDocumentRepository = contractDocumentRepository;
        _workspaceMembershipRepository = workspaceMembershipRepository;
        _localEventBus = localEventBus;
        _mailer = mailer;
        _clock = clock;
    }

    /// <returns>How many reminders were sent.</returns>
    public async Task<int> SendDueAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(_clock.Now);
        var candidates = (await _obligationRepository.GetReminderCandidatesAsync(today, ObligationConstants.ReminderBatchSize, cancellationToken))
            .Where(o => o.NeedsReminder(today) || o.NeedsOverdueNotice(today))
            .ToList();
        if (candidates.Count == 0)
        {
            return 0;
        }

        var documentIds = candidates.Select(o => o.DocumentId).Distinct().ToList();
        var documents = (await _contractDocumentRepository.GetListAsync(d => documentIds.Contains(d.Id), cancellationToken: cancellationToken))
            .ToDictionary(d => d.Id);
        var recipients = candidates.ToDictionary(o => o.Id, o => o.Assignees.Count > 0
            ? o.AssigneeUserIds
            : documents.GetValueOrDefault(o.DocumentId)?.OwnerUserId is { } owner ? [owner] : []);
        var active = (await _workspaceMembershipRepository.GetActiveUserIdsAsync(
            recipients.Values.SelectMany(ids => ids).Distinct().ToList(), cancellationToken)).ToHashSet();

        var sent = 0;
        foreach (var obligation in candidates)
        {
            var overdue = obligation.IsOverdue(today);
            if (overdue)
            {
                obligation.MarkOverdueNotified();
            }
            else
            {
                obligation.MarkReminded();
            }

            if (!documents.TryGetValue(obligation.DocumentId, out var document))
            {
                continue;
            }

            foreach (var userId in recipients[obligation.Id].Where(active.Contains))
            {
                await NotifyAsync(obligation, userId, document.Title, overdue, cancellationToken);
                sent++;
            }
        }

        await _obligationRepository.UpdateManyAsync(candidates, autoSave: true, cancellationToken);
        return sent;
    }

    private async Task NotifyAsync(Obligation obligation, Guid userId, string documentTitle, bool overdue, CancellationToken cancellationToken)
    {
        await _localEventBus.PublishAsync(new WorkFinishedEto(
            userId, obligation.TenantId, overdue ? LiveEventKind.ObligationOverdue : LiveEventKind.ObligationDue, obligation.DocumentId,
            Subject(obligation, documentTitle), Succeeded: true, FailureCode: null));

        try
        {
            await _mailer.SendAsync(new ObligationReminderMail(
                userId, obligation.TenantId!.Value, obligation.DocumentId, documentTitle, obligation.Kind, obligation.Title, obligation.DueDate, overdue),
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogWarning(exception, "The reminder mail of obligation {ObligationId} could not be sent.", obligation.Id);
        }
    }

    /// <summary>"Document title · manual title", or the document title alone for a derived obligation (the kind names it).</summary>
    private static string Subject(Obligation obligation, string documentTitle) =>
        obligation.Title is { } title ? $"{documentTitle} · {title}" : documentTitle;
}
