using SupportToolsServerApiContracts.Models;
using SupportToolsServerCore.Domain.ProjectModelTemplates;

namespace SupportToolsServer.Application.ProjectModelTemplates;

internal static class ProjectModelTemplateContractMapper
{
    //ჩანაწერის ტიპის სახელი რეესტრის შეცდომებში (RecordWithNameNotFound, ConcurrencyConflict)
    public const string EntityName = "ProjectModelTemplate";

    public static StsProjectModelTemplateDataModel ToContractModel(this ProjectModelTemplate projectModelTemplate)
    {
        return new StsProjectModelTemplateDataModel
        {
            Name = projectModelTemplate.Name,
            Content = projectModelTemplate.Content,
            Version = projectModelTemplate.Version
        };
    }
}
