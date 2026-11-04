namespace myspace.shared.RabbitMQ.messages
{
    public sealed record GenerateCurrentTasksMessage(Guid ParentTaskId);
}
