using SupportToolsServerApiContracts.Models;
using SystemTools.Application.Abstractions.Messaging;

namespace SupportToolsServer.Application.ProjectModelTemplates.GetProjectModelTemplateByName;

public sealed class GetProjectModelTemplateByNameQuery : IQuery<StsProjectModelTemplateDataModel>
{
    public GetProjectModelTemplateByNameQuery(string name)
    {
        Name = name;
    }

    public string Name { get; }
}
