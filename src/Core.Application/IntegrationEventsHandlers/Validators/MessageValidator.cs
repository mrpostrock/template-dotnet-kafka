using Core.Application.Integrations.Events;
using FluentValidation;

namespace Core.Application.IntegrationEventsHandlers.Validators;

public class MessageValidator : AbstractValidator<MainKafkaIntegrationEvent>
{
    public MessageValidator()
    {
        RuleFor(x => x.Type).NotEmpty();
    }
}