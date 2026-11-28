using System.Threading.Channels;
using BuenaOnda.Application.Common;
using Microsoft.Extensions.Logging;

namespace BuenaOnda.Infrastructure.Email;

/// <summary>
/// Cola en memoria de correos por enviar. Los pendientes se pierden si la API se detiene.
/// </summary>
internal sealed class EmailQueue(ILogger<EmailQueue> logger) : IEmailSender
{
    private const int Capacity = 100;

    private readonly Channel<EmailMessage> _channel = Channel.CreateBounded<EmailMessage>(Capacity);

    public ChannelReader<EmailMessage> Pending => _channel.Reader;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        // No se espera a que haya lugar: la demora delataría el estado de la cola.
        if (!_channel.Writer.TryWrite(message))
        {
            logger.LogError("Se descartó un correo: la cola de envío está llena");
        }

        return Task.CompletedTask;
    }
}
