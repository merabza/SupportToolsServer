using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using Serilog;
using SupportToolsServer.Application.ProjectModelTemplates.DeleteProjectModelTemplate;
using SupportToolsServer.Application.ProjectModelTemplates.GetProjectModelTemplateByName;
using SupportToolsServer.Application.ProjectModelTemplates.GetProjectModelTemplates;
using SupportToolsServer.Application.ProjectModelTemplates.UpdateProjectModelTemplate;
using SupportToolsServer.Tests.TestInfrastructure;
using SupportToolsServer.WebApi.Endpoints.V1;
using SupportToolsServerApiContracts.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;
using Xunit;

namespace SupportToolsServer.Tests.WebApi.Endpoints.V1;

public sealed class ProjectModelTemplatesEndpointsTests
{
    private static Mock<ICommandHandler<UpdateProjectModelTemplateCommand, int>> UpdateHandler(Result<int> result)
    {
        var handler = new Mock<ICommandHandler<UpdateProjectModelTemplateCommand, int>>();
        handler.Setup(h => h.Handle(It.IsAny<UpdateProjectModelTemplateCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return handler;
    }

    private static Mock<IQueryHandler<GetProjectModelTemplateByNameQuery, StsProjectModelTemplateDataModel>> GetHandler(
        Result<StsProjectModelTemplateDataModel> result)
    {
        return HandlerMocks.Query<GetProjectModelTemplateByNameQuery, StsProjectModelTemplateDataModel>(result);
    }

    //Debug.WriteLine goes to the Trace listeners and Release builds leave it out, so there the line must be missing.
    //Other tests trace in parallel, so only this line is looked for
    private static async Task AssertDebugTrace(string expectedLine, Func<Task> call)
    {
        using var trace = new CollectingTraceListener();
        Trace.Listeners.Add(trace);
        try
        {
            await call();
        }
        finally
        {
            Trace.Listeners.Remove(trace);
        }

#if DEBUG
        Assert.Contains(expectedLine, trace.Lines);
#else
        Assert.DoesNotContain(expectedLine, trace.Lines);
#endif
    }

    [Fact]
    public async Task UseProjectModelTemplatesEndpoints_MapsTheListGetUpdateAndDeleteRoutes()
    {
        (bool mapped, List<string> routes) = await MappedRoutes.Of(app => app.UseProjectModelTemplatesEndpoints(null));

        Assert.True(mapped);
        Assert.Equal([
            "DELETE api/v1/projectmodeltemplates/delete/{key}", "GET api/v1/projectmodeltemplates",
            "GET api/v1/projectmodeltemplates/{key}", "POST api/v1/projectmodeltemplates/update/{key}"
        ], routes);
    }

    [Fact]
    public async Task UseProjectModelTemplatesEndpoints_LogsTheStartAndTheEnd()
    {
        var logger = new Mock<ILogger>();

        await MappedRoutes.Of(app => app.UseProjectModelTemplatesEndpoints(logger.Object));

        logger.Verify(l => l.Information("{MethodName} Started", "UseProjectModelTemplatesEndpoints"), Times.Once);
        logger.Verify(l => l.Information("{MethodName} Finished", "UseProjectModelTemplatesEndpoints"), Times.Once);
    }

    [Fact]
    public async Task UseProjectModelTemplatesEndpoints_RequiresAuthorizationOnEveryRoute()
    {
        (_, List<string> routes) = await MappedRoutes.Of(app => app.UseProjectModelTemplatesEndpoints(null));

        List<string> protectedRoutes =
            await MappedRoutes.RequiringAuthorization(app => app.UseProjectModelTemplatesEndpoints(null));

        Assert.NotEmpty(routes);
        Assert.Equal(routes, protectedRoutes);
    }

    [Fact]
    public async Task GetProjectModelTemplates_ReturnsTheListOfTheHandler()
    {
        List<StsProjectModelTemplateDataModel> projectModelTemplates =
            [TestData.ProjectModelTemplateModel("ReduxApp", "redux-typescript", 2)];
        var handler =
            HandlerMocks.Query<GetProjectModelTemplatesQuery, List<StsProjectModelTemplateDataModel>>(
                projectModelTemplates);
        using var cancellation = new CancellationTokenSource();

        Results<Ok<List<StsProjectModelTemplateDataModel>>, ProblemHttpResult> result =
            await ProjectModelTemplatesEndpoints.GetProjectModelTemplates(handler.Object, cancellation.Token);

        Assert.Same(projectModelTemplates,
            Assert.IsType<Ok<List<StsProjectModelTemplateDataModel>>>(result.Result).Value);
        handler.Verify(h => h.Handle(It.IsAny<GetProjectModelTemplatesQuery>(), cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetProjectModelTemplates_ReturnsTheErrorAsAProblem()
    {
        var handler = HandlerMocks.Query<GetProjectModelTemplatesQuery, List<StsProjectModelTemplateDataModel>>(
            Result.Failure<List<StsProjectModelTemplateDataModel>>(Error.Failure("Db", "Database failure")));

        Results<Ok<List<StsProjectModelTemplateDataModel>>, ProblemHttpResult> result =
            await ProjectModelTemplatesEndpoints.GetProjectModelTemplates(handler.Object);

        Assert.Equal(StatusCodes.Status500InternalServerError,
            Assert.IsType<ProblemHttpResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetProjectModelTemplates_WritesTheHandlerItCallsToTheDebugTrace()
    {
        await AssertDebugTrace("Call GetProjectModelTemplatesQueryHandler from GetProjectModelTemplates",
            () => ProjectModelTemplatesEndpoints.GetProjectModelTemplates(HandlerMocks
                .Query<GetProjectModelTemplatesQuery, List<StsProjectModelTemplateDataModel>>(
                    new List<StsProjectModelTemplateDataModel>()).Object));
    }

    [Fact]
    public async Task GetProjectModelTemplateByName_ReturnsTheRecordOfTheRouteKey()
    {
        StsProjectModelTemplateDataModel projectModelTemplate =
            TestData.ProjectModelTemplateModel("ReduxApp", "redux-typescript", 4);
        var handler = GetHandler(projectModelTemplate);
        using var cancellation = new CancellationTokenSource();

        Results<Ok<StsProjectModelTemplateDataModel>, ProblemHttpResult> result =
            await ProjectModelTemplatesEndpoints.GetProjectModelTemplateByName("ReduxApp", handler.Object,
                cancellation.Token);

        Assert.Same(projectModelTemplate, Assert.IsType<Ok<StsProjectModelTemplateDataModel>>(result.Result).Value);
        handler.Verify(
            h => h.Handle(It.Is<GetProjectModelTemplateByNameQuery>(q => q.Name == "ReduxApp"), cancellation.Token),
            Times.Once);
    }

    [Fact]
    public async Task GetProjectModelTemplateByName_ReturnsRecordWithNameNotFoundAsAProblem()
    {
        var handler =
            GetHandler(Error.NotFound("RecordWithNameNotFound", "ProjectModelTemplate With Name VueApp Not Found"));

        Results<Ok<StsProjectModelTemplateDataModel>, ProblemHttpResult> result =
            await ProjectModelTemplatesEndpoints.GetProjectModelTemplateByName("VueApp", handler.Object);

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
        Assert.Equal("RecordWithNameNotFound", problem.ProblemDetails.Title);
        Assert.Equal("ProjectModelTemplate With Name VueApp Not Found", problem.ProblemDetails.Detail);
    }

    [Fact]
    public async Task GetProjectModelTemplateByName_WritesTheHandlerItCallsToTheDebugTrace()
    {
        await AssertDebugTrace(
            "Call GetProjectModelTemplateByNameQueryHandler for ReduxApp from GetProjectModelTemplateByName",
            () => ProjectModelTemplatesEndpoints.GetProjectModelTemplateByName("ReduxApp",
                GetHandler(TestData.ProjectModelTemplateModel("ReduxApp")).Object));
    }

    //The route key wins over the name of the body, as in updategitrepo
    [Fact]
    public async Task UpdateProjectModelTemplate_UpsertsTheBodyUnderTheRouteKeyAndReturnsTheNewVersion()
    {
        StsProjectModelTemplateDataModel projectModelTemplate =
            TestData.ProjectModelTemplateModel("Other", "redux-typescript", 3);
        Mock<ICommandHandler<UpdateProjectModelTemplateCommand, int>> handler = UpdateHandler(4);
        using var cancellation = new CancellationTokenSource();

        Results<Ok<int>, ProblemHttpResult> result = await ProjectModelTemplatesEndpoints.UpdateProjectModelTemplate(
            "ReduxApp", projectModelTemplate, handler.Object, cancellation.Token);

        Assert.Equal(4, Assert.IsType<Ok<int>>(result.Result).Value);
        handler.Verify(
            h => h.Handle(
                It.Is<UpdateProjectModelTemplateCommand>(c =>
                    c.ProjectModelTemplate == projectModelTemplate && c.ProjectModelTemplate.Name == "ReduxApp" &&
                    c.ProjectModelTemplate.Content == "redux-typescript" && c.ProjectModelTemplate.Version == 3),
                cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task UpdateProjectModelTemplate_ReturnsConcurrencyConflictAsAProblem()
    {
        Mock<ICommandHandler<UpdateProjectModelTemplateCommand, int>> handler = UpdateHandler(Error.Conflict(
            "ConcurrencyConflict", "ProjectModelTemplate ReduxApp Version Conflict: Expected 2, Actual 3"));

        Results<Ok<int>, ProblemHttpResult> result = await ProjectModelTemplatesEndpoints.UpdateProjectModelTemplate(
            "ReduxApp", TestData.ProjectModelTemplateModel("ReduxApp", "redux-typescript", 2), handler.Object);

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(StatusCodes.Status409Conflict, problem.StatusCode);
        Assert.Equal("ConcurrencyConflict", problem.ProblemDetails.Title);
        Assert.Equal("ProjectModelTemplate ReduxApp Version Conflict: Expected 2, Actual 3",
            problem.ProblemDetails.Detail);
    }

    [Fact]
    public async Task UpdateProjectModelTemplate_WritesTheHandlerItCallsToTheDebugTrace()
    {
        await AssertDebugTrace(
            "Call UpdateProjectModelTemplateCommandHandler for ReduxApp from UpdateProjectModelTemplate",
            () => ProjectModelTemplatesEndpoints.UpdateProjectModelTemplate("ReduxApp",
                TestData.ProjectModelTemplateModel("ReduxApp"), UpdateHandler(1).Object));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(5)]
    public async Task DeleteProjectModelTemplate_DeletesTheRouteKeyWithTheQueryVersion(int? version)
    {
        var handler = HandlerMocks.Command<DeleteProjectModelTemplateCommand>(Result.Success());
        using var cancellation = new CancellationTokenSource();

        Results<Ok, ProblemHttpResult> result =
            await ProjectModelTemplatesEndpoints.DeleteProjectModelTemplate("ReduxApp", version, handler.Object,
                cancellation.Token);

        Assert.IsType<Ok>(result.Result);
        handler.Verify(
            h => h.Handle(It.Is<DeleteProjectModelTemplateCommand>(c => c.Name == "ReduxApp" && c.Version == version),
                cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task DeleteProjectModelTemplate_ReturnsConcurrencyConflictAsAProblem()
    {
        var handler = HandlerMocks.Command<DeleteProjectModelTemplateCommand>(Error.Conflict("ConcurrencyConflict",
            "ProjectModelTemplate ReduxApp Version Conflict: Expected 1, Actual 2"));

        Results<Ok, ProblemHttpResult> result =
            await ProjectModelTemplatesEndpoints.DeleteProjectModelTemplate("ReduxApp", 1, handler.Object);

        var problem = Assert.IsType<ProblemHttpResult>(result.Result);
        Assert.Equal(StatusCodes.Status409Conflict, problem.StatusCode);
        Assert.Equal("ConcurrencyConflict", problem.ProblemDetails.Title);
    }

    [Fact]
    public async Task DeleteProjectModelTemplate_WritesTheHandlerItCallsToTheDebugTrace()
    {
        await AssertDebugTrace(
            "Call DeleteProjectModelTemplateCommandHandler for ReduxApp from DeleteProjectModelTemplate",
            () => ProjectModelTemplatesEndpoints.DeleteProjectModelTemplate("ReduxApp", null,
                HandlerMocks.Command<DeleteProjectModelTemplateCommand>(Result.Success()).Object));
    }

    //ASP.NET Core leaves %2F in a route value (Host/RouteKeyTests shows it on the real pipeline), so the endpoints
    //turn it back into the / of the name
    [Theory]
    [InlineData("@scope%2Fname")]
    [InlineData("@scope%2fname")]
    public async Task EveryEndpointWithAKey_GivesTheHandlerTheSlashOfTheName(string key)
    {
        var get = GetHandler(TestData.ProjectModelTemplateModel("@scope/name"));
        Mock<ICommandHandler<UpdateProjectModelTemplateCommand, int>> update = UpdateHandler(1);
        var delete = HandlerMocks.Command<DeleteProjectModelTemplateCommand>(Result.Success());
        StsProjectModelTemplateDataModel body = TestData.ProjectModelTemplateModel("other");

        await ProjectModelTemplatesEndpoints.GetProjectModelTemplateByName(key, get.Object);
        await ProjectModelTemplatesEndpoints.UpdateProjectModelTemplate(key, body, update.Object);
        await ProjectModelTemplatesEndpoints.DeleteProjectModelTemplate(key, 1, delete.Object);

        get.Verify(
            h => h.Handle(It.Is<GetProjectModelTemplateByNameQuery>(q => q.Name == "@scope/name"),
                It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("@scope/name", body.Name);
        delete.Verify(
            h => h.Handle(It.Is<DeleteProjectModelTemplateCommand>(c => c.Name == "@scope/name"),
                It.IsAny<CancellationToken>()), Times.Once);
    }
}
