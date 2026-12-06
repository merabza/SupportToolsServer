using SystemTools.Application.Abstractions.Messaging;

namespace SupportToolsServer.Application.ProjectModelTemplates.DeleteProjectModelTemplate;

//Version მოსალოდნელი ვერსიაა. null ნიშნავს უპირობო წაშლას, ხელით რედაქტორებისთვის
public sealed class DeleteProjectModelTemplateCommand : ICommand
{
    public DeleteProjectModelTemplateCommand(string name, int? version)
    {
        Name = name;
        Version = version;
    }

    public string Name { get; }

    public int? Version { get; }
}
