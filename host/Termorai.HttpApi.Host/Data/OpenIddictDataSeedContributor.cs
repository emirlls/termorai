using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using OpenIddict.Abstractions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace Termorai.Data;

/// <summary>
/// Registers the API scope and the public clients that log users in with the password grant:
/// the web app and Swagger UI.
/// </summary>
public class OpenIddictDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IOpenIddictApplicationManager _openIddictApplicationManager;
    private readonly IOpenIddictScopeManager _openIddictScopeManager;
    private readonly IConfiguration _configuration;

    public OpenIddictDataSeedContributor(
        IOpenIddictApplicationManager openIddictApplicationManager,
        IOpenIddictScopeManager openIddictScopeManager,
        IConfiguration configuration
    )
    {
        _openIddictApplicationManager = openIddictApplicationManager;
        _openIddictScopeManager = openIddictScopeManager;
        _configuration = configuration;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        // Clients and scopes are host-level; tenant seeding (a new workspace) must not create them again.
        if (context.TenantId is not null)
        {
            return;
        }

        await CreateApiScopeAsync();
        await CreatePasswordClientAsync(_configuration[AuthConstants.AppClientIdKey] ?? AuthConstants.DefaultAppClientId, "Termorai App");
        await CreatePasswordClientAsync(_configuration[AuthConstants.SwaggerClientIdKey] ?? AuthConstants.DefaultSwaggerClientId, "Swagger UI");
    }

    private async Task CreateApiScopeAsync()
    {
        if (await _openIddictScopeManager.FindByNameAsync(AuthConstants.Scope) is not null)
        {
            return;
        }

        await _openIddictScopeManager.CreateAsync(new OpenIddictScopeDescriptor
        {
            Name = AuthConstants.Scope,
            DisplayName = "Termorai API",
            Resources = { AuthConstants.Audience }
        });
    }

    private async Task CreatePasswordClientAsync(string clientId, string displayName)
    {
        if (await _openIddictApplicationManager.FindByClientIdAsync(clientId) is not null)
        {
            return;
        }

        await _openIddictApplicationManager.CreateAsync(new OpenIddictApplicationDescriptor
        {
            ClientId = clientId,
            DisplayName = displayName,
            ClientType = OpenIddictConstants.ClientTypes.Public,
            ConsentType = OpenIddictConstants.ConsentTypes.Implicit,
            Permissions =
            {
                OpenIddictConstants.Permissions.Endpoints.Token,
                OpenIddictConstants.Permissions.Endpoints.Revocation,
                OpenIddictConstants.Permissions.GrantTypes.Password,
                OpenIddictConstants.Permissions.GrantTypes.RefreshToken,
                OpenIddictConstants.Permissions.Scopes.Email,
                OpenIddictConstants.Permissions.Scopes.Profile,
                OpenIddictConstants.Permissions.Scopes.Roles,
                OpenIddictConstants.Permissions.Prefixes.Scope + OpenIddictConstants.Scopes.OfflineAccess,
                OpenIddictConstants.Permissions.Prefixes.Scope + AuthConstants.Scope
            }
        });
    }
}
