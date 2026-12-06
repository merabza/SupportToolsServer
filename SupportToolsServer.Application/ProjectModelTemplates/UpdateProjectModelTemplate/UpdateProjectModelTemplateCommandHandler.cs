using System.Threading;
using System.Threading.Tasks;
using SupportToolsServer.Application.Registry;
using SupportToolsServerApiContracts.Models;
using SupportToolsServerCore.Domain.ProjectModelTemplates;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace SupportToolsServer.Application.ProjectModelTemplates.UpdateProjectModelTemplate;

public sealed class UpdateProjectModelTemplateCommandHandler : ICommandHandler<UpdateProjectModelTemplateCommand, int>
{
    private readonly IProjectModelTemplateRepository _projectModelTemplateRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProjectModelTemplateCommandHandler(IProjectModelTemplateRepository projectModelTemplateRepository,
        IUnitOfWork unitOfWork)
    {
        _projectModelTemplateRepository = projectModelTemplateRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<int>> Handle(UpdateProjectModelTemplateCommand command,
        CancellationToken cancellationToken)
    {
        StsProjectModelTemplateDataModel model = command.ProjectModelTemplate;

        //Version 0 — შექმნა, N — განახლება მხოლოდ მაშინ, თუ შენახული ვერსია N-ია
        ProjectModelTemplate? stored = await _projectModelTemplateRepository.GetByName(model.Name, cancellationToken);
        Result versionResult = RecordVersions.Check(ProjectModelTemplateContractMapper.EntityName, model.Name,
            model.Version, stored?.Version);
        if (versionResult.IsFailure)
        {
            return versionResult.Error;
        }

        ProjectModelTemplate projectModelTemplate;
        if (stored is null)
        {
            projectModelTemplate = ProjectModelTemplate.Create(model.Name, model.Content);
            _projectModelTemplateRepository.Add(projectModelTemplate);
        }
        else
        {
            stored.Update(model.Name, model.Content);
            _projectModelTemplateRepository.Update(stored);
            projectModelTemplate = stored;
        }

        Result saveResult = await RecordVersions.SaveChanges(_unitOfWork, ProjectModelTemplateContractMapper.EntityName,
            model.Name, model.Version,
            async ct => (await _projectModelTemplateRepository.GetByName(model.Name, ct))?.Version, cancellationToken);
        if (saveResult.IsFailure)
        {
            return saveResult.Error;
        }

        return projectModelTemplate.Version;
    }
}
