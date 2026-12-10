using System;

namespace Termorai.Identity;

/// <summary>What workspace pages show about a user; never more than name and e-mail.</summary>
public sealed record UserSummary(Guid Id, string? UserName, string? Email, string? FullName);
