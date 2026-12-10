using System;
using Termorai.Constants;
using Termorai.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Notifications;

/// <summary>
/// Tells a user that background AI work of theirs finished. The tenant is where the result lives (a company's
/// candidate), not where the notification is read: the user sees their notifications from every company.
/// </summary>
public class Notification : CreationAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public LiveEventKind Kind { get; private set; }

    /// <summary>The record whose page shows the result.</summary>
    public Guid SubjectId { get; private set; }

    /// <summary>A short title of that record, kept as it was when the work finished.</summary>
    public string? Subject { get; private set; }

    public bool Succeeded { get; private set; }
    public string? FailureCode { get; private set; }
    public DateTime? ReadTime { get; private set; }

    protected Notification()
    {
    }

    public Notification(
        Guid id,
        Guid? tenantId,
        Guid userId,
        LiveEventKind kind,
        Guid subjectId,
        string? subject,
        bool succeeded,
        string? failureCode
    ) : base(id)
    {
        TenantId = tenantId;
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Kind = Enum.IsDefined(kind) ? kind : throw new ArgumentOutOfRangeException(nameof(kind));
        SubjectId = Check.NotDefaultOrNull<Guid>(subjectId, nameof(subjectId));
        Subject = Shorten(subject, NotificationConstants.SubjectMaxLength);
        Succeeded = succeeded;
        FailureCode = succeeded ? null : Shorten(failureCode, NotificationConstants.FailureCodeMaxLength);
    }

    public bool IsRead => ReadTime.HasValue;

    /// <summary>Keeps the first read time.</summary>
    public void MarkRead(DateTime now)
    {
        ReadTime ??= now;
    }

    /// <summary>A notification must never fail the finished work it reports: overlong text is cut, not rejected.</summary>
    private static string? Shorten(string? text, int maxLength)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength].TrimEnd();
    }
}
