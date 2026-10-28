namespace worker
{
    public interface IRabbitMessageHandler<in TMessage> where TMessage : class
    {
        Task HandleAsync(TMessage message, CancellationToken cancellationToken);
    }
}