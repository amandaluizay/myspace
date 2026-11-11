using myspace.database.entities;
using myspace.domain.enums;
using System.Text.Json;

namespace myspace.application.extensions
{
    public static class OutboxMessageExtensions
    {
        public static OutboxMessage SetErrorWithRetry(this OutboxMessage message, Exception exception)
        {
            message.Status = EProcessStatus.Error;
            message.ModifiedTimestamp = DateTime.UtcNow;
            message.Attempts++;
            message.Error = exception.Message.Length <= 4000
                ? exception.Message
                : exception.Message[..4000];
            message.NextAttemptAtUtc = DateTime.UtcNow.Add(GetRetryDelay(message.Attempts));

            return message;
        }

        public static T? ExtractMessage<T>(this OutboxMessage message) where T : class
        {
            if(message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            if (string.IsNullOrWhiteSpace(message.Payload))
            {
                throw new InvalidOperationException("Payload is empty.");
            }

            return JsonSerializer.Deserialize<T>(message.Payload);
        }

        private static TimeSpan GetRetryDelay(int attempts)
        {
            var seconds = Math.Min(300, Math.Pow(2, Math.Min(attempts, 8)));
            return TimeSpan.FromSeconds(seconds);
        }
    }
}
