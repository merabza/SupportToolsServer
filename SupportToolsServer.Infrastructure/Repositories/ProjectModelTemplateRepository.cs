using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SupportToolsServerCore.Application.Abstractions;
using SupportToolsServerCore.Domain.ProjectModelTemplates;

namespace SupportToolsServer.Infrastructure.Repositories;

public sealed class ProjectModelTemplateRepository : IProjectModelTemplateRepository
{
    private readonly ISupportToolsServerDbContext _dbContext;

    public ProjectModelTemplateRepository(ISupportToolsServerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    //ჩანაწერები თვალყურის დევნების გარეშე იკითხება, ცვლილებები კი Add/Update/Delete-ით რეგისტრირდება
    public Task<List<ProjectModelTemplate>> GetAll(CancellationToken cancellationToken)
    {
        return _dbContext.ProjectModelTemplates.AsNoTracking().ToListAsync(cancellationToken);
    }

    //სახელი რეგისტრის გარეშე (OrdinalIgnoreCase) მეხსიერებაში ედრება, რომ შედეგი ბაზის collation-ზე არ იყოს
    //დამოკიდებული. ჯერ მხოლოდ Id და Name იკითხება, მერე კი მხოლოდ ნაპოვნი ჩანაწერი შიგთავსით
    public async Task<ProjectModelTemplate?> GetByName(string name, CancellationToken cancellationToken)
    {
        var names = await _dbContext.ProjectModelTemplates.AsNoTracking().Select(x => new { x.Id, x.Name })
            .ToListAsync(cancellationToken);
        ProjectModelTemplateId? id = names
            .SingleOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))?.Id;
        if (id is null)
        {
            return null;
        }

        return await _dbContext.ProjectModelTemplates.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    //წაკითხული ეგზემპლარის ვერსია concurrency token-ის ორიგინალია: DELETE ... WHERE Version = <წაკითხული>
    public void Delete(ProjectModelTemplate o)
    {
        _dbContext.ProjectModelTemplates.Remove(o);
    }

    public void Add(ProjectModelTemplate crudEntity)
    {
        _dbContext.ProjectModelTemplates.Add(crudEntity);
    }

    public void Update(ProjectModelTemplate crudEntity)
    {
        _dbContext.ProjectModelTemplates.Update(crudEntity).ExpectPreviousVersion();
    }
}
