using Csiusa.Operations.Core.Notifications;
using Csiusa.Operations.Infra.Email;
using Microsoft.Extensions.DependencyInjection;

namespace Csiusa.Operations.Infra;

internal static class OperationsInfra
{
    public static IServiceCollection AddOperationsInfra(this IServiceCollection services) =>
        services.AddSingleton<IEmailSender, LoggingEmailSender>();
}
