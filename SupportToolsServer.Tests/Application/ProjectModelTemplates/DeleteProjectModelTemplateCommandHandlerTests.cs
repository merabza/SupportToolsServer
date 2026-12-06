using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Moq;
using SupportToolsServer.Application.ProjectModelTemplates.DeleteProjectModelTemplate;
using SupportToolsServer.Tests.TestInfrastructure;
using SupportToolsServerCore.Domain.ProjectModelTemplates;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;
using Xunit;

namespace SupportToolsServer.Tests.Application.ProjectModelTemplates;

public sealed class DeleteProjectModelTemplateCommandHandlerTests
{
    private readonly ProjectModelTemplate _projectModelTemplate =
        TestData.NewProjectModelTemplate("ReduxApp", "redux-typescript", 3);

    private readonly Mock<IProjectModelTemplateRepository> _projectModelTemplates = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private Task<Result> Handle(string name, int? version, CancellationToken cancellationToken = default)
    {
        var handler = new DeleteProjectModelTemplateCommandHandler(_projectModelTemplates.Object, _unitOfWork.Object);
        return handler.Handle(new DeleteProjectModelTemplateCommand(name, version), cancellationToken);
    }

    private void GivenStored(string name)
    {
        _projectModelTemplates.Setup(r => r.GetByName(name, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_projectModelTemplate);
    }

    private void VerifyNothingDeleted()
    {
        _projectModelTemplates.Verify(r => r.Delete(It.IsAny<ProjectModelTemplate>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ReturnsRecordWithNameNotFound_WhenThereIsNoSuchName()
    {
        _projectModelTemplates.Setup(r => r.GetByName("VueApp", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectModelTemplate?)null);

        Result result = await Handle("VueApp", 1);

        Assert.Equal("RecordWithNameNotFound", result.Error.Code);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal("ProjectModelTemplate With Name VueApp Not Found", result.Error.Description);
        VerifyNothingDeleted();
    }

    //Nothing references a project template, so there is no usage check
    [Fact]
    public async Task Handle_DeletesTheRecord_WhenTheExpectedVersionIsStored()
    {
        GivenStored("REDUXAPP");
        using var cancellation = new CancellationTokenSource();

        Result result = await Handle("REDUXAPP", 3, cancellation.Token);

        Assert.True(result.IsSuccess);
        _projectModelTemplates.Verify(r => r.Delete(_projectModelTemplate), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public async Task Handle_ReturnsConcurrencyConflict_WhenAnotherVersionIsStored(int version)
    {
        GivenStored("ReduxApp");

        Result result = await Handle("ReduxApp", version);

        Assert.Equal("ConcurrencyConflict", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal($"ProjectModelTemplate ReduxApp Version Conflict: Expected {version}, Actual 3",
            result.Error.Description);
        VerifyNothingDeleted();
    }

    //The manual editors delete without a version
    [Fact]
    public async Task Handle_DeletesTheRecordOfAnyVersion_WithoutAnExpectedVersion()
    {
        GivenStored("ReduxApp");

        Result result = await Handle("ReduxApp", null);

        Assert.True(result.IsSuccess);
        _projectModelTemplates.Verify(r => r.Delete(_projectModelTemplate), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    //The DELETE is based on the version that was read, also without an expected version
    [Fact]
    public async Task Handle_ReturnsConcurrencyConflict_WhenTheRecordChangesBeforeTheSave()
    {
        _projectModelTemplates.SetupSequence(r => r.GetByName("ReduxApp", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_projectModelTemplate)
            .ReturnsAsync(TestData.NewProjectModelTemplate("ReduxApp", "Changed", 4));
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException());

        Result result = await Handle("ReduxApp", null);

        Assert.Equal("ConcurrencyConflict", result.Error.Code);
        Assert.Equal("ProjectModelTemplate ReduxApp Version Conflict: Expected 3, Actual 4", result.Error.Description);
    }

    [Fact]
    public async Task Handle_ReturnsRecordWithNameNotFound_WhenTheRecordIsDeletedBeforeTheSave()
    {
        _projectModelTemplates.SetupSequence(r => r.GetByName("ReduxApp", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_projectModelTemplate).ReturnsAsync((ProjectModelTemplate?)null);
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException());

        Result result = await Handle("ReduxApp", 3);

        Assert.Equal("RecordWithNameNotFound", result.Error.Code);
    }
}
