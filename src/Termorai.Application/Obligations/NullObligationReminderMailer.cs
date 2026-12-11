using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Termorai.Obligations;

/// <summary>Used when no host replaces it: reminders stay in-app.</summary>
[Dependency(TryRegister = true)]
public class NullObligationReminderMailer : IObligationReminderMailer, ITransientDependency
{
    public Task SendAsync(ObligationReminderMail mail, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
