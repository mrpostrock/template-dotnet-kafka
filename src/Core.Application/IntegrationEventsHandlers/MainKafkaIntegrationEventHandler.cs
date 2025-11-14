using Core.Application.IntegrationEventsHandlers.Validators;
using Core.Application.Integrations.Events;
using Core.Domain;
using Core.Domain.Objects;
using FluentValidation;
using KafkaFlow;
using Microsoft.Extensions.Logging;
using NewRelic.Api.Agent;

namespace Core.Application.IntegrationEventsHandlers;

public class MainKafkaIntegrationEventHandler(
    ITemplateProvider templateProvider,
    MessageValidator messageValidator,
    ILogger<MainKafkaIntegrationEventHandler> logger)
    : IMessageHandler<MainKafkaIntegrationEvent>
{
    [Transaction]
    public async Task Handle(IMessageContext context, MainKafkaIntegrationEvent message)
    {
        logger.LogInformation("Processing {EventName}", nameof(MainKafkaIntegrationEvent));

        var validationResult = await messageValidator.ValidateAsync(message, CancellationToken.None);

        if (!validationResult.IsValid)
            throw new ValidationException(validationResult.Errors);

        await templateProvider.CreateTemplateObjectAsync(new TemplateDomainObject());
        await templateProvider.GetTemplateObjectAsync(new TemplateDomainObject());
        await templateProvider.UpdateTemplateObjectAsync(new TemplateDomainObject());
        await templateProvider.DeleteTemplateObjectAsync(new TemplateDomainObject());

        logger.LogInformation("Finished processing {EventName}", nameof(MainKafkaIntegrationEvent));
    }
}