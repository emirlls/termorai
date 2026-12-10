using System;
using System.Net;
using System.Net.Sockets;

namespace Termorai.AiServices;

/// <summary>
/// Contract text and prompts must never leave the server, so the AI service address has to be a loopback,
/// private-network or container-internal host.
/// </summary>
public static class LocalAiServiceUrlValidator
{
    private static readonly string[] LocalHostNames = ["localhost", "ai", "host.docker.internal"];
    private static readonly string[] LocalHostSuffixes = [".internal", ".local", ".localhost"];

    public static Uri Validate(string? value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || !IsLocalHost(uri.Host))
        {
            throw new InvalidOperationException(
                $"{LocalAiServiceOptions.SectionName}:{nameof(LocalAiServiceOptions.BaseUrl)} must point to a local or private AI service.");
        }

        return uri;
    }

    public static bool IsLocalHost(string host)
    {
        foreach (var name in LocalHostNames)
        {
            if (host.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        foreach (var suffix in LocalHostSuffixes)
        {
            if (host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return IPAddress.TryParse(host.Trim('[', ']'), out var address) && IsPrivateAddress(address);
    }

    private static bool IsPrivateAddress(IPAddress address)
    {
        if (IPAddress.IsLoopback(address) || address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6UniqueLocal)
        {
            return true;
        }

        if (address.AddressFamily != AddressFamily.InterNetwork)
        {
            return false;
        }

        var bytes = address.GetAddressBytes();
        return bytes[0] == 10
               || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
               || (bytes[0] == 192 && bytes[1] == 168)
               || (bytes[0] == 169 && bytes[1] == 254);
    }
}
