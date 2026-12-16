using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Termorai.Constants;
using Termorai.Dtos.Platform;
using Termorai.Dtos.Workspaces;
using Termorai.Enums;
using Termorai.Repositories.Workspaces;
using Termorai.Security;
using Termorai.Services.Platform;
using Termorai.Services.Workspaces;
using Volo.Abp;
using Volo.Abp.Authorization;
using Xunit;

namespace Termorai.Platform;

/// <summary>
/// With the platform setting on (the default), a signed-in user without a workspace opens one for their company and
/// becomes its administrator; with it off, workspaces are opened by invitation only.
/// </summary>
public class SelfServiceWorkspaceTests : TermoraiApplicationTestBase
{
    private IWorkspaceOnboardingAppService Onboarding => GetRequiredService<IWorkspaceOnboardingAppService>();
    private IPlatformSettingAppService PlatformSettings => GetRequiredService<IPlatformSettingAppService>();
    private FakePlatformSettingStore SettingStore => GetRequiredService<FakePlatformSettingStore>();

    [Fact]
    public async Task A_user_without_a_workspace_opens_their_company_and_administers_it()
    {
        (await Onboarding.GetAsync()).CanCreateWorkspace.ShouldBeTrue();

        var membership = await Onboarding.CreateWorkspaceAsync(new WorkspaceSelfServiceCreateDto("  Leylek Teknoloji AŞ "));

        membership.Role.ShouldBe(WorkspaceRole.TenantAdmin);
        (await ActiveWorkspacesOfAyseAsync()).ShouldBe([membership.TenantId]);
        Permissions.Find(membership.TenantId, TestUsers.Ayse.Id).ShouldNotBeNull().ShouldNotBeEmpty();
        (await Onboarding.GetAsync()).CanCreateWorkspace.ShouldBeFalse();
    }

    [Fact]
    public async Task With_the_setting_off_workspaces_are_opened_by_invitation_only()
    {
        SettingStore.SelfServiceWorkspaces = false;

        (await Onboarding.GetAsync()).CanCreateWorkspace.ShouldBeFalse();
        var error = await Should.ThrowAsync<BusinessException>(
            () => Onboarding.CreateWorkspaceAsync(new WorkspaceSelfServiceCreateDto("Leylek Teknoloji AŞ")));
        error.Code.ShouldBe(ExceptionCodes.Platform.SelfServiceDisabled);
        (await ActiveWorkspacesOfAyseAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_member_of_a_workspace_cannot_open_another_one_on_their_own()
    {
        await JoinAsync(WorkspaceA, TestUsers.Ayse, WorkspaceRole.Reader);

        (await Onboarding.GetAsync()).CanCreateWorkspace.ShouldBeFalse();
        var error = await Should.ThrowAsync<BusinessException>(
            () => Onboarding.CreateWorkspaceAsync(new WorkspaceSelfServiceCreateDto("Leylek Teknoloji AŞ")));
        error.Code.ShouldBe(ExceptionCodes.Platform.AlreadyInWorkspace);
        (await ActiveWorkspacesOfAyseAsync()).ShouldBe([WorkspaceA]);
    }

    [Fact]
    public async Task The_platform_admin_turns_the_setting_off_and_on()
    {
        (await PlatformSettings.GetAsync()).SelfServiceWorkspaces.ShouldBeTrue();

        (await PlatformSettings.UpdateAsync(new PlatformSettingsDto(false))).SelfServiceWorkspaces.ShouldBeFalse();
        SettingStore.SelfServiceWorkspaces.ShouldBeFalse();

        (await PlatformSettings.UpdateAsync(new PlatformSettingsDto(true))).SelfServiceWorkspaces.ShouldBeTrue();
    }

    [Fact]
    public async Task A_workspace_cannot_read_or_change_the_platform_settings()
    {
        using (InWorkspace(WorkspaceA))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => PlatformSettings.GetAsync());
            await Should.ThrowAsync<AbpAuthorizationException>(() => PlatformSettings.UpdateAsync(new PlatformSettingsDto(false)));
        }
    }

    /// <summary>Read from the memberships: the tenant names behind GetMine live in the host database.</summary>
    private async Task<System.Guid[]> ActiveWorkspacesOfAyseAsync() =>
        (await GetRequiredService<IWorkspaceMembershipRepository>().GetActiveListByUserIdAcrossTenantsAsync(TestUsers.Ayse.Id))
        .Select(m => m.TenantId!.Value)
        .ToArray();
}
