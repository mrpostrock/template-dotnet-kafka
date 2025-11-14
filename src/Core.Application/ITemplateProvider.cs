using Core.Domain;
using Core.Domain.Objects;

namespace Core.Application;

public interface ITemplateProvider
{
    Task CreateTemplateObjectAsync(TemplateDomainObject templateDomainObject);
    Task DeleteTemplateObjectAsync(TemplateDomainObject templateDomainObject);
    Task UpdateTemplateObjectAsync(TemplateDomainObject templateDomainObject);
    Task<TemplateDomainObject> GetTemplateObjectAsync(TemplateDomainObject templateDomainObject);
}
