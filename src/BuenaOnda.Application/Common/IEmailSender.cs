namespace BuenaOnda.Application.Common;

/// <summary>
/// Envío de correo.
/// </summary>
/// <remarks>
/// La entrega puede ser posterior al retorno: los fallos de envío no llegan a quien lo pide, para que
/// ni la demora ni el resultado de una solicitud dependan del servidor de correo.
/// </remarks>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

/// <summary>Correo en texto plano.</summary>
public sealed record EmailMessage(string To, string Subject, string Body, string? FromName = null);
