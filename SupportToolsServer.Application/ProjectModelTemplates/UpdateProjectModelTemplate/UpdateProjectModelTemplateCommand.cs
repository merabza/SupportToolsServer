using SupportToolsServerApiContracts.Models;
using SystemTools.Application.Abstractions.Messaging;

namespace SupportToolsServer.Application.ProjectModelTemplates.UpdateProjectModelTemplate;

//upsert ვერსიით (CLAUDE.md, Registry conventions). ProjectModelTemplate.Version მოსალოდნელი ვერსიაა,
//ProjectModelTemplate.Name-ს კი ენდპოინტი მისამართის key-ით ავსებს. პასუხი ჩანაწერის ახალი ვერსიაა
public sealed class UpdateProjectModelTemplateCommand : ICommand<int>
{
    public UpdateProjectModelTemplateCommand(StsProjectModelTemplateDataModel projectModelTemplate)
    {
        ProjectModelTemplate = projectModelTemplate;
    }

    public StsProjectModelTemplateDataModel ProjectModelTemplate { get; }
}
