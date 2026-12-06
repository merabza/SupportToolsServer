using System.Collections.Generic;
using SupportToolsServerApiContracts.Models;
using SystemTools.Application.Abstractions.Messaging;

namespace SupportToolsServer.Application.ProjectModelTemplates.GetProjectModelTemplates;

public sealed class GetProjectModelTemplatesQuery : IQuery<List<StsProjectModelTemplateDataModel>>;
