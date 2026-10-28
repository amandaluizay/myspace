namespace worker.attributes
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class QueueConsumerAttribute : Attribute
    {
        public string QueueName { get; }
        public QueueConsumerAttribute(string queueName)
        {
            if(string.IsNullOrEmpty(queueName))
            {
                throw new ArgumentException("Queue name cannot be null or empty.", nameof(queueName));
            }

            QueueName = queueName;
        }
    }
}