using System;
using System.Threading.Tasks;
using Termorai.Security;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Testing;
using Volo.Abp.Uow;

namespace Termorai;

public abstract class TermoraiTestBase<TStartupModule> : AbpIntegratedTest<TStartupModule>
    where TStartupModule : IAbpModule
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }

    /// <summary>Runs the rest of the test (until disposed) as the given user.</summary>
    protected IDisposable LoginAs(TestUser user)
    {
        return GetRequiredService<ICurrentPrincipalAccessor>().Change(user.ToPrincipal());
    }

    protected async Task<TResult> AsUserAsync<TResult>(TestUser user, Func<Task<TResult>> action)
    {
        using (LoginAs(user))
        {
            return await action();
        }
    }

    protected async Task AsUserAsync(TestUser user, Func<Task> action)
    {
        using (LoginAs(user))
        {
            await action();
        }
    }

    protected virtual async Task<TResult> WithUnitOfWorkAsync<TResult>(Func<Task<TResult>> func)
    {
        using var scope = ServiceProvider.CreateScope();
        var unitOfWorkManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();

        using var unitOfWork = unitOfWorkManager.Begin(new AbpUnitOfWorkOptions());
        var result = await func();
        await unitOfWork.CompleteAsync();
        return result;
    }
}
