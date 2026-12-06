using System.Threading;
using System.Threading.Tasks;
using SupportToolsServer.Application.Registry;
using SupportToolsServerApiContracts.Errors;
using SupportToolsServerCore.Domain.ProjectModelTemplates;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace SupportToolsServer.Application.ProjectModelTemplates.DeleteProjectModelTemplate;

//პროექტის შაბლონს არავინ მიმართავს (კლიენტის პროექტები შაბლონის სახელს არ ინახავენ), ამიტომ გამოყენების შემოწმება
//არ სჭირდება
public sealed class DeleteProjectModelTemplateCommandHandler : ICommandHandler<DeleteProjectModelTemplateCommand>
{
    private readonly IProjectModelTemplateRepository _projectModelTemplateRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteProjectModelTemplateCommandHandler(IProjectModelTemplateRepository projectModelTemplateRepository,
        IUnitOfWork unitOfWork)
    {
        _projectModelTemplateRepository = projectModelTemplateRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteProjectModelTemplateCommand command, CancellationToken cancellationToken)
    {
        ProjectModelTemplate? projectModelTemplate =
            await _projectModelTemplateRepository.GetByName(command.Name, cancellationToken);
        if (projectModelTemplate is null)
        {
            return SupportToolsServerApiClientErrors.RecordWithNameNotFound(
                ProjectModelTemplateContractMapper.EntityName, command.Name);
        }

        if (command.Version is not null && command.Version.Value != projectModelTemplate.Version)
        {
            return SupportToolsServerApiClientErrors.ConcurrencyConflict(ProjectModelTemplateContractMapper.EntityName,
                command.Name, command.Version.Value, projectModelTemplate.Version);
        }

        _projectModelTemplateRepository.Delete(projectModelTemplate);
        return await RecordVersions.SaveChanges(_unitOfWork, ProjectModelTemplateContractMapper.EntityName,
            command.Name, projectModelTemplate.Version,
            async ct => (await _projectModelTemplateRepository.GetByName(command.Name, ct))?.Version,
            cancellationToken);
    }
}
