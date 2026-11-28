using MailKit.Security;

namespace BuenaOnda.Infrastructure.Email;

/// <summary>
/// Configuración de la sección <c>Email</c>.
/// </summary>
internal sealed class SmtpOptions
{
    public const string SectionName = "Email";

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; }

    public string From { get; set; } = string.Empty;

    public string? UserName { get; set; }

    public string? Password { get; set; }

    /// <summary>Cifrado de la conexión. Se exige STARTTLS salvo que se configure otra cosa.</summary>
    public SecureSocketOptions Security { get; set; } = SecureSocketOptions.StartTls;
}
