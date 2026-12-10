using System.Security.Claims;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;

namespace Termorai.Security;

/// <summary>
/// Everybody is <see cref="TestUsers.Ayse"/> unless a test switches user with
/// <c>ICurrentPrincipalAccessor.Change(...)</c> (see <c>TermoraiTestBase.LoginAs</c>).
/// </summary>
[Dependency(ReplaceServices = true)]
public class FakeCurrentPrincipalAccessor : ThreadCurrentPrincipalAccessor
{
    protected override ClaimsPrincipal GetClaimsPrincipal()
    {
        return TestUsers.Ayse.ToPrincipal();
    }
}
