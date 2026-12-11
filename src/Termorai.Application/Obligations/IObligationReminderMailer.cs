using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Enums;

namespace Termorai.Obligations;

/// <param name="Title">The manual title; null for a derived obligation, which the mail names by <paramref name="Kind"/>.</param>
public sealed record ObligationReminderMail(
    Guid UserId,
    Guid TenantId,
    Guid DocumentId,
    string DocumentTitle,
    ObligationKind Kind,
    string? Title,
    DateOnly DueDate,
    bool IsOverdue
);

/// <summary>Sends an obligation reminder by e-mail. The host renders and sends it; without one, nothing is mailed.</summary>
public interface IObligationReminderMailer
{
    Task SendAsync(ObligationReminderMail mail, CancellationToken cancellationToken = default);
}
