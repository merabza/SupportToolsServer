using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Serilog;
using SupportToolsServer.Application.ProjectModelTemplates.DeleteProjectModelTemplate;
using SupportToolsServer.Application.ProjectModelTemplates.GetProjectModelTemplateByName;
using SupportToolsServer.Application.ProjectModelTemplates.GetProjectModelTemplates;
using SupportToolsServer.Application.ProjectModelTemplates.UpdateProjectModelTemplate;
using SupportToolsServerApiContracts.Models;
using SupportToolsServerApiContracts.V1.Routes;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;
using WebSystemTools.WebApi.Abstractions.Infrastructure;

namespace SupportToolsServer.WebApi.Endpoints.V1;

//რეესტრის არეალი: პროექტების შაბლონები, თითო JSON დოკუმენტად (CLAUDE.md, Registry conventions). Debug-ის კვალი
//მხოლოდ სახელს ასახელებს: შიგთავსი საიდუმლოა
// ReSharper disable once UnusedType.Global
public static class ProjectModelTemplatesEndpoints
{
    public static bool UseProjectModelTemplatesEndpoints(this IEndpointRouteBuilder endpoints, ILogger? debugLogger)
    {
        debugLogger?.Information("{MethodName} Started", nameof(UseProjectModelTemplatesEndpoints));

        RouteGroupBuilder group = endpoints
            .MapGroup(SupportToolsServerApiRoutes.ApiBase + SupportToolsServerApiRoutes.ProjectModelTemplates.Base)
            .RequireAuthorization();

        group.MapGet(SupportToolsServerApiRoutes.ProjectModelTemplates.List, GetProjectModelTemplates);
        group.MapGet(SupportToolsServerApiRoutes.ProjectModelTemplates.ByKey, GetProjectModelTemplateByName);
        group.MapPost(SupportToolsServerApiRoutes.ProjectModelTemplates.Update, UpdateProjectModelTemplate);
        group.MapDelete(SupportToolsServerApiRoutes.ProjectModelTemplates.Delete, DeleteProjectModelTemplate);

        debugLogger?.Information("{MethodName} Finished", nameof(UseProjectModelTemplatesEndpoints));

        return true;
    }

    // GET api/v1/projectmodeltemplates
    public static async Task<Results<Ok<List<StsProjectModelTemplateDataModel>>, ProblemHttpResult>>
        GetProjectModelTemplates(
            IQueryHandler<GetProjectModelTemplatesQuery, List<StsProjectModelTemplateDataModel>> handler,
            CancellationToken cancellationToken = default)
    {
        Debug.WriteLine($"Call {nameof(GetProjectModelTemplatesQueryHandler)} from {nameof(GetProjectModelTemplates)}");

        Result<List<StsProjectModelTemplateDataModel>> result =
            await handler.Handle(new GetProjectModelTemplatesQuery(), cancellationToken);

        return result
            .Match<List<StsProjectModelTemplateDataModel>,
                Results<Ok<List<StsProjectModelTemplateDataModel>>, ProblemHttpResult>>(
                projectModelTemplates => TypedResults.Ok(projectModelTemplates),
                errors => (ProblemHttpResult)CustomResults.Problem(errors));
    }

    // GET api/v1/projectmodeltemplates/{key}
    public static async Task<Results<Ok<StsProjectModelTemplateDataModel>, ProblemHttpResult>>
        GetProjectModelTemplateByName([FromRoute] string key,
            IQueryHandler<GetProjectModelTemplateByNameQuery, StsProjectModelTemplateDataModel> handler,
            CancellationToken cancellationToken = default)
    {
        string name = RouteKeys.Decode(key);
        Debug.WriteLine(
            $"Call {nameof(GetProjectModelTemplateByNameQueryHandler)} for {name} from {nameof(GetProjectModelTemplateByName)}");

        Result<StsProjectModelTemplateDataModel> result =
            await handler.Handle(new GetProjectModelTemplateByNameQuery(name), cancellationToken);

        return result
            .Match<StsProjectModelTemplateDataModel, Results<Ok<StsProjectModelTemplateDataModel>, ProblemHttpResult>>(
                projectModelTemplate => TypedResults.Ok(projectModelTemplate),
                errors => (ProblemHttpResult)CustomResults.Problem(errors));
    }

    // POST api/v1/projectmodeltemplates/update/{key}
    //ტანის Version მოსალოდნელი ვერსიაა (0 — შექმნა), პასუხი კი ჩანაწერის ახალი ვერსია
    public static async Task<Results<Ok<int>, ProblemHttpResult>> UpdateProjectModelTemplate([FromRoute] string key,
        [FromBody] StsProjectModelTemplateDataModel projectModelTemplate,
        ICommandHandler<UpdateProjectModelTemplateCommand, int> handler, CancellationToken cancellationToken = default)
    {
        //მისამართში მითითებული სახელი უპირატესია ტანში გადმოცემულზე
        projectModelTemplate.Name = RouteKeys.Decode(key);
        Debug.WriteLine(
            $"Call {nameof(UpdateProjectModelTemplateCommandHandler)} for {projectModelTemplate.Name} from {nameof(UpdateProjectModelTemplate)}");

        Result<int> result = await handler.Handle(new UpdateProjectModelTemplateCommand(projectModelTemplate),
            cancellationToken);

        return result.Match<int, Results<Ok<int>, ProblemHttpResult>>(version => TypedResults.Ok(version),
            errors => (ProblemHttpResult)CustomResults.Problem(errors));
    }

    // DELETE api/v1/projectmodeltemplates/delete/{key}?version=N
    //version-ის გარეშე წაშლა უპირობოა
    public static async Task<Results<Ok, ProblemHttpResult>> DeleteProjectModelTemplate([FromRoute] string key,
        [FromQuery] int? version, ICommandHandler<DeleteProjectModelTemplateCommand> handler,
        CancellationToken cancellationToken = default)
    {
        string name = RouteKeys.Decode(key);
        Debug.WriteLine(
            $"Call {nameof(DeleteProjectModelTemplateCommandHandler)} for {name} from {nameof(DeleteProjectModelTemplate)}");

        Result result = await handler.Handle(new DeleteProjectModelTemplateCommand(name, version), cancellationToken);

        return result.Match<Results<Ok, ProblemHttpResult>>(() => TypedResults.Ok(),
            errors => (ProblemHttpResult)CustomResults.Problem(errors));
    }
}
