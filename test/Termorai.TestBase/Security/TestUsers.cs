using System;
using System.Collections.Generic;
using System.Security.Claims;
using Volo.Abp.Security.Claims;

namespace Termorai.Security;

/// <summary>Members of the test workspaces.</summary>
public static class TestUsers
{
    public static readonly TestUser Ayse = new(Guid.Parse("a0000000-0000-0000-0000-000000000001"), "ayse", "Ayşe", "Yılmaz");
    public static readonly TestUser Mehmet = new(Guid.Parse("b0000000-0000-0000-0000-000000000001"), "mehmet", "Mehmet", "Demir");
    public static readonly TestUser Zeynep = new(Guid.Parse("c0000000-0000-0000-0000-000000000001"), "zeynep", "Zeynep", "Kaya");
}

public sealed record TestUser(Guid Id, string UserName, string Name, string Surname)
{
    public ClaimsPrincipal ToPrincipal()
    {
        return new ClaimsPrincipal(new ClaimsIdentity(
            new List<Claim>
            {
                new(AbpClaimTypes.UserId, Id.ToString()),
                new(AbpClaimTypes.UserName, UserName),
                new(AbpClaimTypes.Name, Name),
                new(AbpClaimTypes.SurName, Surname)
            },
            authenticationType: "Test"));
    }
}
