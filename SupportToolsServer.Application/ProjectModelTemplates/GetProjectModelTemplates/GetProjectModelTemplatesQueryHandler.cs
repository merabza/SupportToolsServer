using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SupportToolsServerApiContracts.Models;
using SupportToolsServerCore.Domain.ProjectModelTemplates;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;

namespace SupportToolsServer.Application.ProjectModelTemplates.GetProjectModelTemplates;

public sealed class GetProjectModelTemplatesQueryHandler :
    IQueryHandler<GetProjectModelTemplatesQuery, List<StsProjectModelTemplateDataModel>>
{
    private readonly IProjectModelTemplateRepository _projectModelTemplateRepository;

    public GetProjectModelTemplatesQueryHandler(IProjectModelTemplateRepository projectModelTemplateRepository)
    {
        _projectModelTemplateRepository = projectModelTemplateRepository;
    }

    public async Task<Result<List<StsProjectModelTemplateDataModel>>> Handle(GetProjectModelTemplatesQuery query,
        CancellationToken cancellationToken)
    {
        List<ProjectModelTemplate> projectModelTemplates =
            await _projectModelTemplateRepository.GetAll(cancellationToken);

        List<StsProjectModelTemplateDataModel> projectModelTemplateModels =
        [
            .. projectModelTemplates.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .Select(x => x.ToContractModel())
        ];
        return projectModelTemplateModels;
    }
}
