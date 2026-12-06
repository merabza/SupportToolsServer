using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using SupportToolsServer.Application.ProjectModelTemplates;
using SupportToolsServer.Application.ProjectModelTemplates.GetProjectModelTemplateByName;
using SupportToolsServer.Application.ProjectModelTemplates.GetProjectModelTemplates;
using SupportToolsServer.Tests.TestInfrastructure;
using SupportToolsServerApiContracts.Models;
using SupportToolsServerCore.Domain.ProjectModelTemplates;
using SystemTools.SharedKernel;
using Xunit;

namespace SupportToolsServer.Tests.Application.ProjectModelTemplates;

public sealed class ProjectModelTemplateQueryHandlersTests
{
    private readonly Mock<IProjectModelTemplateRepository> _projectModelTemplates = new();

    private Task<Result<StsProjectModelTemplateDataModel>> GetByName(string name)
    {
        return new GetProjectModelTemplateByNameQueryHandler(_projectModelTemplates.Object).Handle(
            new GetProjectModelTemplateByNameQuery(name), CancellationToken.None);
    }

    //The order ignores case, so it differs from the ordinal one
    [Fact]
    public async Task GetProjectModelTemplates_ReturnsEveryFieldAndTheVersionInNameOrder()
    {
        _projectModelTemplates.Setup(r => r.GetAll(It.IsAny<CancellationToken>())).ReturnsAsync([
            TestData.NewProjectModelTemplate("web", "cra-template-web"),
            TestData.NewProjectModelTemplate("app", "cra-template-app", 4),
            TestData.NewProjectModelTemplate("Redux", "redux", 2)
        ]);
        using var cancellation = new CancellationTokenSource();

        Result<List<StsProjectModelTemplateDataModel>> result =
            await new GetProjectModelTemplatesQueryHandler(_projectModelTemplates.Object).Handle(
                new GetProjectModelTemplatesQuery(), cancellation.Token);

        Assert.Equal(["app", "Redux", "web"], result.Value.Select(x => x.Name));
        Assert.Equal(["cra-template-app", "redux", "cra-template-web"], result.Value.Select(x => x.Content));
        Assert.Equal([4, 2, 1], result.Value.Select(x => x.Version));
        _projectModelTemplates.Verify(r => r.GetAll(cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetProjectModelTemplateByName_ReturnsTheRecordWithItsVersion()
    {
        _projectModelTemplates.Setup(r => r.GetByName("REDUXAPP", It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NewProjectModelTemplate("ReduxApp", "redux-typescript", 5));

        Result<StsProjectModelTemplateDataModel> result = await GetByName("REDUXAPP");

        Assert.Equal("ReduxApp", result.Value.Name);
        Assert.Equal("redux-typescript", result.Value.Content);
        Assert.Equal(5, result.Value.Version);
    }

    [Fact]
    public async Task GetProjectModelTemplateByName_ReturnsRecordWithNameNotFound_WhenThereIsNoSuchName()
    {
        _projectModelTemplates.Setup(r => r.GetByName("VueApp", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectModelTemplate?)null);

        Result<StsProjectModelTemplateDataModel> result = await GetByName("VueApp");

        Assert.Equal("RecordWithNameNotFound", result.Error.Code);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal("ProjectModelTemplate With Name VueApp Not Found", result.Error.Description);
    }

    [Fact]
    public void ToContractModel_CopiesEveryField()
    {
        StsProjectModelTemplateDataModel model = TestData.NewProjectModelTemplate("ReduxApp", "redux-typescript", 7)
            .ToContractModel();

        Assert.Equal("ReduxApp", model.Name);
        Assert.Equal("redux-typescript", model.Content);
        Assert.Equal(7, model.Version);
    }
}
