using FluentValidation;

namespace SupportToolsServer.Application.ProjectModelTemplates.UpdateProjectModelTemplate;

// ReSharper disable once UnusedType.Global
public sealed class UpdateProjectModelTemplateCommandValidator : AbstractValidator<UpdateProjectModelTemplateCommand>
{
    public UpdateProjectModelTemplateCommandValidator()
    {
        RuleFor(x => x.ProjectModelTemplate).SetValidator(new ProjectModelTemplateModelValidator());
    }
}
