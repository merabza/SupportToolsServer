using System;
using FluentValidation.Results;
using SupportToolsServer.Application.ProjectModelTemplates;
using SupportToolsServer.Application.ProjectModelTemplates.UpdateProjectModelTemplate;
using SupportToolsServer.Tests.TestInfrastructure;
using SupportToolsServerApiContracts.Models;
using Xunit;

namespace SupportToolsServer.Tests.Application.ProjectModelTemplates;

public sealed class ProjectModelTemplateValidatorsTests
{
    private const string MadeUpSecret = "made-up-key-guid-part";

    private static ValidationResult Validate(StsProjectModelTemplateDataModel model)
    {
        return new ProjectModelTemplateModelValidator().Validate(model);
    }

    private static void AssertSingleError(ValidationResult result, string errorCode, string errorMessage)
    {
        ValidationFailure failure = Assert.Single(result.Errors);
        Assert.Equal(errorCode, failure.ErrorCode);
        Assert.Equal(errorMessage, failure.ErrorMessage);
    }

    //The server does not parse the content: placeholders and any shape are accepted
    [Theory]
    [InlineData("""{"ProjectType":"IsService","MainProjectName":"{ProjectName}"}""")]
    [InlineData("not json {Anything}")]
    public void ModelValidator_AcceptsAnyContent(string content)
    {
        Assert.True(Validate(TestData.ProjectModelTemplateModel("Web App", content)).IsValid);
    }

    //A template without its project is meaningless; JSON can still send null for it
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ModelValidator_RejectsAMissingContentNamingTheTemplate(string? content)
    {
        var model = new StsProjectModelTemplateDataModel { Name = "Web App", Content = content! };

        AssertSingleError(Validate(model), "ValueRequired", "Web App.Content Is Required");
    }

    [Fact]
    public void ModelValidator_AcceptsTheMaximumNameLengthAndContentSize()
    {
        Assert.True(Validate(TestData.ProjectModelTemplateModel(new string('n', 100),
            new string('c', StsProjectModelTemplateDataModel.ContentMaxBytes))).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void ModelValidator_RejectsAMissingName(string name)
    {
        AssertSingleError(Validate(TestData.ProjectModelTemplateModel(name)), "ValueRequired", "Name Is Required");
    }

    [Fact]
    public void ModelValidator_RejectsALongerName()
    {
        AssertSingleError(Validate(TestData.ProjectModelTemplateModel(new string('n', 101))), "ValueTooLong",
            "Name Is Longer Than 100 Characters");
    }

    //The message names the field and never the content, which holds the key part of the encryption key
    [Fact]
    public void ModelValidator_RejectsLargerContentNamingTheTemplateButNotTheContent()
    {
        string content = MadeUpSecret + new string('c', StsProjectModelTemplateDataModel.ContentMaxBytes);

        ValidationResult result = Validate(TestData.ProjectModelTemplateModel("Web App", content));

        AssertSingleError(result, "ValueTooLarge", "Web App.Content Is Larger Than 1048576 Bytes");
        Assert.DoesNotContain(MadeUpSecret, result.Errors[0].ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void ModelValidator_MeasuresTheContentInUtf8Bytes()
    {
        AssertSingleError(Validate(TestData.ProjectModelTemplateModel("Web App", new string('ა', 349526))),
            "ValueTooLarge", "Web App.Content Is Larger Than 1048576 Bytes");
    }

    [Fact]
    public void ModelValidator_NamesOnlyTheContent_WhenTheNameIsMissing()
    {
        ValidationResult result = Validate(new StsProjectModelTemplateDataModel { Name = " ", Content = "" });

        Assert.Equal(2, result.Errors.Count);
        Assert.Contains(result.Errors, e => e.ErrorCode == "ValueRequired" && e.ErrorMessage == "Name Is Required");
        Assert.Contains(result.Errors, e => e.ErrorCode == "ValueRequired" && e.ErrorMessage == "Content Is Required");
    }

    [Fact]
    public void UpdateValidator_AppliesTheModelRules()
    {
        var validator = new UpdateProjectModelTemplateCommandValidator();

        Assert.True(validator
            .Validate(new UpdateProjectModelTemplateCommand(TestData.ProjectModelTemplateModel("Web App", "{}", 3)))
            .IsValid);
        AssertSingleError(
            validator.Validate(new UpdateProjectModelTemplateCommand(TestData.ProjectModelTemplateModel(""))),
            "ValueRequired", "Name Is Required");
    }
}
