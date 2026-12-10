using System;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;

namespace Termorai.Emailing;

/// <summary>Limits for mails a visitor can trigger without signing in (Mail section).</summary>
public class MailSendLimitOptions
{
    /// <summary>Minimum time between two mails of the same kind to the same user.</summary>
    public int CooldownSeconds { get; set; } = 120;

    /// <summary>Mails of one kind a single user can receive per day.</summary>
    public int PerUserPerDay { get; set; } = 5;

    /// <summary>All such mails per day, kept below the mail provider's daily quota (Resend's free plan: 100).</summary>
    public int PerDay { get; set; } = 90;
}

/// <summary>
/// nginx limits requests per IP address; this limits the mails themselves, so many addresses together can neither
/// flood one inbox nor use up the provider's quota. The API runs as a single instance on the VDS, so the counters
/// live in its memory (a restart clears them, which only loosens the limits for that day). A refused mail is skipped
/// silently: the caller answers the same way, as for unknown addresses.
/// </summary>
public class MailSendLimiter : ISingletonDependency
{
    private const string KeyPrefix = "Termorai:mail";

    private readonly object _sync = new();
    private readonly IMemoryCache _cache;
    private readonly IClock _clock;
    private readonly MailSendLimitOptions _options;
    private readonly ILogger<MailSendLimiter> _logger;

    public MailSendLimiter(
        IMemoryCache cache,
        IClock clock,
        IOptions<MailSendLimitOptions> options,
        ILogger<MailSendLimiter> logger)
    {
        _cache = cache;
        _clock = clock;
        _options = options.Value;
        _logger = logger;
    }

    public bool TryAcquire(string kind, Guid userId)
    {
        var day = _clock.Now.ToString("yyyyMMdd");
        var cooldownKey = $"{KeyPrefix}:{kind}:cooldown:{userId:N}";
        var userKey = $"{KeyPrefix}:{kind}:user:{userId:N}:{day}";
        var siteKey = $"{KeyPrefix}:all:{day}";

        lock (_sync)
        {
            if (_cache.TryGetValue(cooldownKey, out _))
            {
                _logger.LogInformation("Skipped a {Kind} mail to user {UserId}: sent less than {Seconds} s ago.", kind, userId, _options.CooldownSeconds);
                return false;
            }

            var userCount = _cache.Get<int>(userKey);
            if (userCount >= _options.PerUserPerDay)
            {
                _logger.LogWarning("Skipped a {Kind} mail to user {UserId}: daily limit of {Limit} reached.", kind, userId, _options.PerUserPerDay);
                return false;
            }

            var siteCount = _cache.Get<int>(siteKey);
            if (siteCount >= _options.PerDay)
            {
                _logger.LogWarning("Skipped a {Kind} mail: the daily limit of {Limit} mails for the whole site is reached.", kind, _options.PerDay);
                return false;
            }

            _cache.Set(cooldownKey, true, TimeSpan.FromSeconds(_options.CooldownSeconds));
            _cache.Set(userKey, userCount + 1, TimeSpan.FromDays(2));
            _cache.Set(siteKey, siteCount + 1, TimeSpan.FromDays(2));
            return true;
        }
    }
}
