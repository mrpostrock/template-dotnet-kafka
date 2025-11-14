
using AwsSqs.Client.Notification;

namespace AwsSqs.Client.Providers
{
    public interface IAwsSqsProvider
    {
        Task SendMessageAsync(NotificationMessage message, CancellationToken cancellationToken);
    }
}