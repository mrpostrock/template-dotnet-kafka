using KafkaFlow.Producers;
using Worker.Producer.IntegrationEvent;

namespace Worker.Producer;

public class Worker(ILogger<Worker> logger, IProducerAccessor producerAccessor) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var producer = producerAccessor.GetProducer("customer-events");
        var fakeEvent = new MainKafkaIntegrationEvent()
        {
            Type = "test-type"
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
            
            try
            {
                _ = await producer.ProduceAsync(
                    null,
                    fakeEvent
                );
                
                logger.LogInformation("Message delivered");
            }
            catch (Exception e)
            {
                logger.LogError(e, "Error producing event");
            }
            
            await Task.Delay(1000, stoppingToken);
        }
    }
}