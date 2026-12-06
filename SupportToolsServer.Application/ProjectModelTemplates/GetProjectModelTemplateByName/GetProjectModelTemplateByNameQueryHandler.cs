using System.Threading;
using System.Threading.Tasks;
using SupportToolsServerApiContracts.Errors;
using SupportToolsServerApiContracts.Models;
using SupportToolsServerCore.Domain.ProjectModelTemplates;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace SupportToolsServer.Application.ProjectModelTemplates.GetProjectModelTemplateByName;

public sealed class GetProjectModelTemplateByNameQueryHandler :
    IQueryHandler<GetProjectModelTemplateByNameQuery, StsProjectModelTemplateDataModel>
{
    private readonly IProjectModelTemplateRepository _projectModelTemplateRepository;

    public GetProjectModelTemplateByNameQueryHandler(IProjectModelTemplateRepository projectModelTemplateRepository)
    {
        _projectModelTemplateRepository = projectModelTemplateRepository;
    }

    public async Task<Result<StsProjectModelTemplateDataModel>> Handle(GetProjectModelTemplateByNameQuery query,
        CancellationToken cancellationToken)
    {
        ProjectModelTemplate? projectModelTemplate =
            await _projectModelTemplateRepository.GetByName(query.Name, cancellationToken);
        if (projectModelTemplate is null)
        {
            return SupportToolsServerApiClientErrors.RecordWithNameNotFound(
                ProjectModelTemplateContractMapper.EntityName, query.Name);
        }

        return projectModelTemplate.ToContractModel();
    }
}
