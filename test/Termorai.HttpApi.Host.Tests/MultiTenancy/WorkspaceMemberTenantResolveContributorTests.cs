using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Termorai.Entities.Workspaces;
using Termorai.Enums;
using Termorai.Repositories.Workspaces;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace Termorai.MultiTenancy;

/// <summary>The resolver decides which workspace's data a signed-in user's request reads, so every way around it is checked.</summary>
public class WorkspaceMemberTenantResolveContributorTests
{
    private static readonly Guid UserId = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    private static readonly Guid Member = Guid.Parse("10000000-0000-0000-0000-00000000000a");
    private static readonly Guid Other = Guid.Parse("10000000-0000-0000-0000-00000000000b");

    [Fact]
    public async Task A_member_gets_the_workspace_named_in_the_header()
    {
        var context = await ResolveAsync(header: Member.ToString(), memberOf: [Member]);

        context.Handled.ShouldBeTrue();
        context.TenantIdOrName.ShouldBe(Member.ToString());
    }

    [Fact]
    public async Task A_workspace_the_user_is_not_a_member_of_leaves_the_request_in_the_host()
    {
        var context = await ResolveAsync(header: Other.ToString(), memberOf: [Member]);

        context.Handled.ShouldBeTrue(); // no later resolver may take the header unchecked
        context.TenantIdOrName.ShouldBeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("10000000000000000000000000000000a")]
    public async Task A_missing_or_malformed_header_leaves_the_request_in_the_host(string? header)
    {
        var context = await ResolveAsync(header: header, memberOf: [Member]);

        context.Handled.ShouldBeTrue();
        context.TenantIdOrName.ShouldBeNull();
    }

    [Fact]
    public async Task Without_memberships_no_workspace_is_reachable()
    {
        var context = await ResolveAsync(header: Member.ToString(), memberOf: []);

        context.TenantIdOrName.ShouldBeNull();
    }

    [Fact]
    public async Task A_user_of_a_tenant_keeps_that_tenant_whatever_the_header_says()
    {
        var context = await ResolveAsync(header: Other.ToString(), memberOf: [Other], userTenant: Member);

        context.Handled.ShouldBeTrue();
        context.TenantIdOrName.ShouldBe(Member.ToString());
    }

    [Fact]
    public async Task Anonymous_requests_are_left_to_the_other_resolvers()
    {
        var context = await ResolveAsync(header: Member.ToString(), memberOf: [Member], authenticated: false);

        context.Handled.ShouldBeFalse();
        context.TenantIdOrName.ShouldBeNull();
    }

    [Fact]
    public void It_takes_the_place_of_abps_current_user_resolver()
    {
        var options = new AbpTenantResolveOptions();
        options.TenantResolvers.Add(new CurrentUserTenantResolveContributor());
        options.TenantResolvers.Add(new QueryStringTenantResolveContributor());

        WorkspaceMemberTenantResolveContributor.ReplaceCurrentUserContributor(options);

        options.TenantResolvers[0].ShouldBeOfType<WorkspaceMemberTenantResolveContributor>();
        options.TenantResolvers.ShouldNotContain(r => r is CurrentUserTenantResolveContributor);
    }

    [Fact]
    public void Missing_the_current_user_resolver_is_an_error_not_a_silent_gap()
    {
        Should.Throw<InvalidOperationException>(() =>
            WorkspaceMemberTenantResolveContributor.ReplaceCurrentUserContributor(new AbpTenantResolveOptions()));
    }

    private static async Task<ResolveContext> ResolveAsync(string? header, Guid[] memberOf, Guid? userTenant = null,
        bool authenticated = true)
    {
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.IsAuthenticated.Returns(authenticated);
        currentUser.Id.Returns(authenticated ? UserId : null);
        currentUser.TenantId.Returns(userTenant);

        var memberships = new List<WorkspaceMembership>();
        foreach (var tenantId in memberOf)
        {
            memberships.Add(new WorkspaceMembership(Guid.NewGuid(), tenantId, UserId, WorkspaceRole.Reader, DateTime.UtcNow));
        }

        var repository = Substitute.For<IWorkspaceMembershipRepository>();
        repository.GetActiveListByUserIdAcrossTenantsAsync(UserId, Arg.Any<CancellationToken>()).Returns(memberships);

        var httpContext = new DefaultHttpContext();
        var multiTenancyOptions = new AbpAspNetCoreMultiTenancyOptions();
        if (header is not null)
        {
            httpContext.Request.Headers[multiTenancyOptions.TenantKey] = header;
        }

        var services = new ServiceCollection()
            .AddSingleton(currentUser)
            .AddSingleton(repository)
            .AddSingleton(Substitute.For<IUnitOfWorkManager>())
            .AddSingleton<IHttpContextAccessor>(new HttpContextAccessor { HttpContext = httpContext })
            .AddSingleton(Options.Create(multiTenancyOptions))
            .BuildServiceProvider();

        var context = new ResolveContext(services);
        await new WorkspaceMemberTenantResolveContributor().ResolveAsync(context);
        return context;
    }

    /// <summary>ABP ships two TenantResolveContext types (abstractions and implementation); this stands in for both.</summary>
    private sealed class ResolveContext(IServiceProvider serviceProvider) : ITenantResolveContext
    {
        public IServiceProvider ServiceProvider { get; } = serviceProvider;
        public string? TenantIdOrName { get; set; }
        public bool Handled { get; set; }
    }
}
