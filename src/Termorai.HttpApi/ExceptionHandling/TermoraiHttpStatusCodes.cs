using System.Collections.Generic;
using System.Linq;
using System.Net;
using Termorai.Constants;
using Volo.Abp.Reflection;

namespace Termorai.ExceptionHandling;

/// <summary>
/// HTTP status of every business error code. ABP answers unmapped business exceptions with 403, which would
/// hide validation-like errors, so every code defaults to 400 unless it is listed here.
/// </summary>
public static class TermoraiHttpStatusCodes
{
    private static readonly IReadOnlyDictionary<string, HttpStatusCode> Overrides = new Dictionary<string, HttpStatusCode>
    {
        // The caller is not allowed to act on the resource.
        [ExceptionCodes.Workspace.MembershipRequired] = HttpStatusCode.Forbidden,
        [ExceptionCodes.Workspace.AdminRequired] = HttpStatusCode.Forbidden,
        [ExceptionCodes.WorkspaceInvitation.EmailMismatch] = HttpStatusCode.Forbidden,
        [ExceptionCodes.WorkspaceInvitation.VerifiedUserEmailRequired] = HttpStatusCode.Forbidden,
        [ExceptionCodes.ReviewTask.AssigneeOnly] = HttpStatusCode.Forbidden,

        // Unknown records, links or files; also records outside the caller's access, which are not revealed.
        [ExceptionCodes.Workspace.MemberNotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.WorkspaceInvitation.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.WorkspaceInvitation.TenantNotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Collection.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Document.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Document.VersionNotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Processing.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.ExtractedField.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.RiskRule.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.RiskFinding.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Conversation.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.ReviewTask.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Notification.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Platform.WorkspaceNotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.MyAccount.UserNotFound] = HttpStatusCode.NotFound,

        // Links that existed but can no longer be used.
        [ExceptionCodes.WorkspaceInvitation.Expired] = HttpStatusCode.Gone,
        [ExceptionCodes.WorkspaceInvitation.Revoked] = HttpStatusCode.Gone,
        [ExceptionCodes.WorkspaceInvitation.AlreadyAccepted] = HttpStatusCode.Gone,
        [ExceptionCodes.Account.InvalidEmailConfirmationLink] = HttpStatusCode.Gone,

        // Valid request that conflicts with the current state.
        [ExceptionCodes.Workspace.AlreadyActive] = HttpStatusCode.Conflict,
        [ExceptionCodes.Workspace.LastAdmin] = HttpStatusCode.Conflict,
        [ExceptionCodes.Collection.Archived] = HttpStatusCode.Conflict,
        [ExceptionCodes.Collection.NameTaken] = HttpStatusCode.Conflict,
        [ExceptionCodes.Document.Archived] = HttpStatusCode.Conflict,
        [ExceptionCodes.Document.DuplicateVersion] = HttpStatusCode.Conflict,
        [ExceptionCodes.Document.NotReady] = HttpStatusCode.Conflict,
        [ExceptionCodes.Processing.InvalidState] = HttpStatusCode.Conflict,
        [ExceptionCodes.RiskRule.TypeTaken] = HttpStatusCode.Conflict,
        [ExceptionCodes.RiskFinding.InvalidState] = HttpStatusCode.Conflict,
        [ExceptionCodes.Conversation.MessageLimitReached] = HttpStatusCode.Conflict,
        [ExceptionCodes.Conversation.AnswerPending] = HttpStatusCode.Conflict,
        [ExceptionCodes.Conversation.InvalidState] = HttpStatusCode.Conflict,
        [ExceptionCodes.Comparison.VersionNotIndexed] = HttpStatusCode.Conflict,
        [ExceptionCodes.ReviewTask.InvalidTransition] = HttpStatusCode.Conflict,
        [ExceptionCodes.ReviewTask.CommentLimitReached] = HttpStatusCode.Conflict,
        [ExceptionCodes.Platform.WorkspaceNameTaken] = HttpStatusCode.Conflict,

        // Uploaded files.
        [ExceptionCodes.Document.TooLarge] = HttpStatusCode.RequestEntityTooLarge,
        [ExceptionCodes.Document.UnsupportedFormat] = HttpStatusCode.UnsupportedMediaType,
        [ExceptionCodes.Document.UnsafeArchive] = HttpStatusCode.UnprocessableEntity,

        // The local AI runtime; these codes are mostly stored on failed runs and answers.
        [ExceptionCodes.LocalAiService.Unavailable] = HttpStatusCode.ServiceUnavailable,
        [ExceptionCodes.LocalAiService.Timeout] = HttpStatusCode.GatewayTimeout,
        [ExceptionCodes.LocalAiService.InvalidResponse] = HttpStatusCode.BadGateway,
        [ExceptionCodes.LocalAiService.UnprocessableDocument] = HttpStatusCode.UnprocessableEntity
    };

    public static IEnumerable<(string Code, HttpStatusCode StatusCode)> GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(ExceptionCodes))
            .Select(code => (code, Overrides.GetValueOrDefault(code, HttpStatusCode.BadRequest)));
    }
}
