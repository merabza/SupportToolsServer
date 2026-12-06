using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SupportToolsServer.Infrastructure.Repositories;
using SupportToolsServer.Tests.TestInfrastructure;
using SupportToolsServerCore.Domain.ProjectModelTemplates;
using SupportToolsServerDbPart.Db;
using Xunit;

namespace SupportToolsServer.Tests.Infrastructure.Repositories;

public sealed class ProjectModelTemplateRepositoryTests : IAsyncLifetime
{
    private readonly ProjectModelTemplate _projectModelTemplate =
        TestData.NewProjectModelTemplate("ReduxApp", "redux-typescript");

    private SupportToolsServerSqliteDatabase _database = null!;

    public async Task InitializeAsync()
    {
        _database = await SupportToolsServerSqliteDatabase.CreateAsync();
        await using SupportToolsServerDbContext context = _database.NewContext();
        context.ProjectModelTemplates.AddRange(_projectModelTemplate,
            TestData.NewProjectModelTemplate("TypeScriptApp"));
        await context.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _database.DisposeAsync();
    }

    private static async Task<ProjectModelTemplate> Read(SupportToolsServerDbContext context, string name)
    {
        ProjectModelTemplate? projectModelTemplate =
            await new ProjectModelTemplateRepository(context).GetByName(name, CancellationToken.None);
        return Assert.IsType<ProjectModelTemplate>(projectModelTemplate);
    }

    //Only the ids and the names are read to find the template, and its content only when it is found
    [Fact]
    public async Task GetByName_ReturnsNullWithoutReadingAnyContent_WhenThereIsNoSuchName()
    {
        var commands = new ReaderCommandCollector();
        await using SupportToolsServerDbContext context = _database.NewContextWithInterceptor(commands);

        ProjectModelTemplate? found =
            await new ProjectModelTemplateRepository(context).GetByName("VueApp", CancellationToken.None);

        Assert.Null(found);
        Assert.DoesNotContain("\"Content\"", Assert.Single(commands.CommandTexts), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetByName_ReadsTheContentOfTheFoundTemplateOnly()
    {
        var commands = new ReaderCommandCollector();
        await using SupportToolsServerDbContext context = _database.NewContextWithInterceptor(commands);

        ProjectModelTemplate found = await Read(context, "reduxapp");

        Assert.Equal("redux-typescript", found.Content);
        Assert.Equal(2, commands.CommandTexts.Count);
        Assert.DoesNotContain("\"Content\"", commands.CommandTexts.ElementAt(0), StringComparison.Ordinal);
        Assert.Contains("\"Content\"", commands.CommandTexts.ElementAt(1), StringComparison.Ordinal);
    }

    private async Task<ProjectModelTemplate?> Stored(string name)
    {
        await using SupportToolsServerDbContext check = _database.NewContext();
        return await check.ProjectModelTemplates.AsNoTracking().SingleOrDefaultAsync(x => x.Name == name);
    }

    [Fact]
    public async Task GetAll_ReturnsEveryStoredProjectModelTemplateWithoutTrackingIt()
    {
        await using SupportToolsServerDbContext context = _database.NewContext();

        List<ProjectModelTemplate> all =
            await new ProjectModelTemplateRepository(context).GetAll(CancellationToken.None);

        Assert.Equal(["ReduxApp", "TypeScriptApp"], all.Select(x => x.Name).Order());
        Assert.Empty(context.ChangeTracker.Entries());
    }

    //SQLite compares with case, so a case-insensitive result proves that the repository does not depend on the
    //collation of the database
    [Theory]
    [InlineData("ReduxApp")]
    [InlineData("REDUXAPP")]
    [InlineData("Reduxapp")]
    public async Task GetByName_FindsTheNameWithoutCaseAndWithoutTrackingIt(string name)
    {
        await using SupportToolsServerDbContext context = _database.NewContext();

        ProjectModelTemplate found = await Read(context, name);

        Assert.Equal(_projectModelTemplate.Id, found.Id);
        Assert.Equal("ReduxApp", found.Name);
        Assert.Equal("redux-typescript", found.Content);
        Assert.Equal(1, found.Version);
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task GetByName_ReturnsNull_WhenThereIsNoSuchName()
    {
        await using SupportToolsServerDbContext context = _database.NewContext();

        ProjectModelTemplate? found =
            await new ProjectModelTemplateRepository(context).GetByName("VueApp", CancellationToken.None);

        Assert.Null(found);
    }

    [Fact]
    public async Task Add_StoresTheProjectModelTemplateWithItsFirstVersionOnSave()
    {
        await using (SupportToolsServerDbContext context = _database.NewContext())
        {
            new ProjectModelTemplateRepository(context).Add(ProjectModelTemplate.Create("VueApp", "cra-template-vue"));
            await context.SaveChangesAsync();
        }

        ProjectModelTemplate? stored = await Stored("VueApp");
        Assert.NotNull(stored);
        Assert.Equal("cra-template-vue", stored.Content);
        Assert.Equal(1, stored.Version);
    }

    [Fact]
    public async Task Add_IsRefusedOnSave_WhenTheNameIsAlreadyStored()
    {
        await using SupportToolsServerDbContext context = _database.NewContext();
        new ProjectModelTemplateRepository(context).Add(ProjectModelTemplate.Create("ReduxApp", "Other"));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Update_StoresTheDomainUpdateOfTheReadProjectModelTemplateWithItsNewVersion()
    {
        await using (SupportToolsServerDbContext context = _database.NewContext())
        {
            ProjectModelTemplate read = await Read(context, "ReduxApp");
            read.Update("REDUXAPP", "cra-template-redux-typescript");
            new ProjectModelTemplateRepository(context).Update(read);
            await context.SaveChangesAsync();
        }

        ProjectModelTemplate? stored = await Stored("REDUXAPP");
        Assert.NotNull(stored);
        Assert.Equal(_projectModelTemplate.Id, stored.Id);
        Assert.Equal("cra-template-redux-typescript", stored.Content);
        Assert.Equal(2, stored.Version);
    }

    //The version is the concurrency token: the update of a stale read writes nothing
    [Fact]
    public async Task Update_IsRefusedOnSave_WhenTheProjectModelTemplateChangedAfterItWasRead()
    {
        await using SupportToolsServerDbContext first = _database.NewContext();
        await using SupportToolsServerDbContext second = _database.NewContext();
        ProjectModelTemplate readFirst = await Read(first, "ReduxApp");
        ProjectModelTemplate readSecond = await Read(second, "ReduxApp");
        readFirst.Update("ReduxApp", "First");
        new ProjectModelTemplateRepository(first).Update(readFirst);
        await first.SaveChangesAsync();
        readSecond.Update("ReduxApp", "Second");
        new ProjectModelTemplateRepository(second).Update(readSecond);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        ProjectModelTemplate? stored = await Stored("ReduxApp");
        Assert.NotNull(stored);
        Assert.Equal("First", stored.Content);
        Assert.Equal(2, stored.Version);
    }

    [Fact]
    public async Task Delete_RemovesTheProjectModelTemplateOnSave()
    {
        await using (SupportToolsServerDbContext context = _database.NewContext())
        {
            new ProjectModelTemplateRepository(context).Delete(await Read(context, "ReduxApp"));
            await context.SaveChangesAsync();
        }

        await using SupportToolsServerDbContext check = _database.NewContext();
        Assert.Equal(["TypeScriptApp"], await check.ProjectModelTemplates.Select(x => x.Name).ToListAsync());
    }

    [Fact]
    public async Task Delete_IsRefusedOnSave_WhenTheProjectModelTemplateChangedAfterItWasRead()
    {
        await using SupportToolsServerDbContext first = _database.NewContext();
        await using SupportToolsServerDbContext second = _database.NewContext();
        ProjectModelTemplate readFirst = await Read(first, "ReduxApp");
        ProjectModelTemplate readSecond = await Read(second, "ReduxApp");
        readFirst.Update("ReduxApp", "First");
        new ProjectModelTemplateRepository(first).Update(readFirst);
        await first.SaveChangesAsync();
        new ProjectModelTemplateRepository(second).Delete(readSecond);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        Assert.NotNull(await Stored("ReduxApp"));
    }
}
