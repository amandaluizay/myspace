using Microsoft.Extensions.Options;

namespace myspace.shared.RabbitMQ.configuration
{
    public sealed class RabbitMqConfigValidator : IValidateOptions<RabbitMqConfig>
    {
        public ValidateOptionsResult Validate(string? name, RabbitMqConfig options)
        {
            var failures = new List<string>();

            if (string.IsNullOrWhiteSpace(options.HostName))
            {
                failures.Add("RabbitMq:HostName is required.");
            }

            if (options.Port is <= 0 or > 65535)
            {
                failures.Add("RabbitMq:Port must be between 1 and 65535.");
            }

            if (string.IsNullOrWhiteSpace(options.UserName))
            {
                failures.Add("RabbitMq:UserName is required.");
            }

            if (string.IsNullOrWhiteSpace(options.Password))
            {
                failures.Add("RabbitMq:Password is required.");
            }

            return failures.Count > 0
                ? ValidateOptionsResult.Fail(failures)
                : ValidateOptionsResult.Success;
        }
    }
}
