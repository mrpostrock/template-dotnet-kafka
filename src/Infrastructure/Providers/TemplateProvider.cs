using Core.Application;
using Core.Domain;
using Core.Domain.Objects;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Providers;

public class TemplateProvider(ILogger<TemplateProvider> logger) : ITemplateProvider
{
    public Task CreateTemplateObjectAsync(TemplateDomainObject templateDomainObject)
    {
        logger.LogInformation("Create TemplateObjectAsync is called.");
        return Task.CompletedTask;
    }

    public Task DeleteTemplateObjectAsync(TemplateDomainObject templateDomainObject)
    {
        logger.LogInformation("Delete TemplateObjectAsync is called.");
        return Task.CompletedTask;
    }

    public Task UpdateTemplateObjectAsync(TemplateDomainObject templateDomainObject)
    {
        logger.LogInformation("Update TemplateObjectAsync is called.");
        return Task.CompletedTask;
    }

    public Task<TemplateDomainObject> GetTemplateObjectAsync(TemplateDomainObject templateDomainObject)
    {
        logger.LogInformation("Get TemplateObjectAsync is called.");
        return Task.FromResult(templateDomainObject);
    }
}