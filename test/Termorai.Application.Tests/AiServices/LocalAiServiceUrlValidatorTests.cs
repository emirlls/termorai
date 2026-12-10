using System;
using Shouldly;
using Xunit;

namespace Termorai.AiServices;

public class LocalAiServiceUrlValidatorTests
{
    [Theory]
    [InlineData("http://localhost:8000")]
    [InlineData("http://ai:8000")]
    [InlineData("http://127.0.0.1:8000")]
    [InlineData("http://10.0.0.5")]
    [InlineData("http://172.20.0.3:8000")]
    [InlineData("http://192.168.1.10")]
    [InlineData("http://[::1]:8000")]
    [InlineData("http://career-ai.internal")]
    public void Local_and_private_addresses_are_allowed(string url)
    {
        LocalAiServiceUrlValidator.Validate(url).ShouldNotBeNull();
    }

    [Theory]
    [InlineData("https://api.openai.com")]
    [InlineData("http://8.8.8.8")]
    [InlineData("http://172.32.0.1")]
    [InlineData("ftp://localhost")]
    [InlineData("localhost:8000")]
    [InlineData("")]
    [InlineData(null)]
    public void Public_or_malformed_addresses_are_refused(string? url)
    {
        Should.Throw<InvalidOperationException>(() => LocalAiServiceUrlValidator.Validate(url));
    }
}
