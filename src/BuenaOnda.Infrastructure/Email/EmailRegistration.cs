using BuenaOnda.Application.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;

namespace BuenaOnda.Infrastructure.Email;

internal static class EmailRegistration
{
    public static IServiceCollection AddEmailAdapters(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Host)
                    && options.Port is > 0 and <= 65535
                    && MailboxAddress.TryParse(options.From, out _),
                "Definir 'Email:Host', 'Email:Port' y una dirección válida en 'Email:From'.")
            .ValidateOnStart();

        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailSender>(provider => provider.GetRequiredService<EmailQueue>());
        services.AddHostedService<EmailDeliveryService>();

        return services;
    }
}
