using System.Text;
using FluentValidation;
using SupportToolsServer.Application.Validation;
using SupportToolsServerApiContracts.Errors;
using SupportToolsServerApiContracts.Models;
using SupportToolsServerCore.Domain.ProjectModelTemplates;

namespace SupportToolsServer.Application.ProjectModelTemplates;

//პროექტის შაბლონის წესები. სახელის სიგრძე ProjectModelTemplateConfiguration-ის HasMaxLength-ს ემთხვევა. შიგთავსი
//nvarchar(max)-ია, მის აგებულებას სერვერი არ ამოწმებს, ზომას კი UTF-8 ბაიტებით ზღუდავს. შეტყობინებები ველს
//ასახელებენ, შიგთავსს კი არასოდეს. Version-ს წესი არ სჭირდება: უარყოფითი ვერსია არც ერთ ჩანაწერს არ ემთხვევა
public sealed class ProjectModelTemplateModelValidator : AbstractValidator<StsProjectModelTemplateDataModel>
{
    public ProjectModelTemplateModelValidator()
    {
        RuleFor(x => x.Name).RequiredWithMaxLength(_ => nameof(StsProjectModelTemplateDataModel.Name),
            ProjectModelTemplate.NameMaxLength);

        RuleFor(x => x.Content).NotEmpty().WithErrorCode(nameof(SupportToolsServerApiClientErrors.ValueRequired))
            .WithMessage(x => SupportToolsServerApiClientErrors.ValueRequired(ContentValueName(x)).Description)
            .Must(x => x is null || Encoding.UTF8.GetByteCount(x) <= StsProjectModelTemplateDataModel.ContentMaxBytes)
            .WithErrorCode(nameof(SupportToolsServerApiClientErrors.ValueTooLarge)).WithMessage(x =>
                SupportToolsServerApiClientErrors.ValueTooLarge(ContentValueName(x),
                    StsProjectModelTemplateDataModel.ContentMaxBytes).Description);
    }

    private static string ContentValueName(StsProjectModelTemplateDataModel projectModelTemplate)
    {
        return string.IsNullOrWhiteSpace(projectModelTemplate.Name)
            ? nameof(StsProjectModelTemplateDataModel.Content)
            : $"{projectModelTemplate.Name}.{nameof(StsProjectModelTemplateDataModel.Content)}";
    }
}
