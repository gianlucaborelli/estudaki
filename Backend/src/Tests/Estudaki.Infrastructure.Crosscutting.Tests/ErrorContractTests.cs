using System.Reflection;
using System.Text.RegularExpressions;
using FluentValidation;
using FluentValidation.Validators;
using Xunit;

namespace Estudaki.Infrastructure.Crosscutting.Tests;

/// <summary>Issue #3: guards that keep every error in the contract.</summary>
public partial class ErrorContractTests
{
    /// <summary>Runs only in the worker, never for a user: its messages are for the logs.</summary>
    private const string InternalValidator = "RunAiConsultationCommand";

    private static IEnumerable<(string Name, string Text)> Sources(string folder, Func<string, bool>? filter = null)
        => Directory.EnumerateFiles(Path.Combine(CompositionTests.SourceRoot(), folder), "*.cs", SearchOption.AllDirectories)
            .Select(path => path.Replace('\\', '/'))
            .Where(path => !path.Contains("/obj/") && !path.Contains("/bin/") && (filter?.Invoke(path) ?? true))
            .Select(path => (Path.GetFileName(path), File.ReadAllText(path)));

    [GeneratedRegex(@"(?<![\w.])(BadRequest|NotFound|Conflict|Unauthorized|Forbid|UnprocessableEntity|StatusCode|Problem|ValidationProblem)\(|new (ObjectResult|BadRequestObjectResult|NotFoundObjectResult|ProblemDetails|StatusCodeResult)\b|catch \(ValidationException")]
    private static partial Regex HandMadeError();

    [GeneratedRegex(@"\.WithMessage\(|AddError\(\$?""|new ValidationFailure\(|new ValidationException\(\$?""")]
    private static partial Regex FixedText();

    [Fact]
    public void Controllers_do_not_build_errors_by_hand()
    {
        var controllers = Sources("Web/Estudaki.Api/Controllers").ToList();

        Assert.NotEmpty(controllers);
        Assert.Empty(controllers.SelectMany(file => HandMadeError().Matches(file.Text).Select(match => $"{file.Name}: {match.Value}")));
    }

    [Fact]
    public void Every_controller_is_an_api_controller()
        => Assert.Empty(Sources("Web/Estudaki.Api/Controllers", path => path.EndsWith("Controller.cs"))
            .Where(file => !file.Text.Contains("[ApiController]")).Select(file => file.Name));

    [Fact]
    public void The_application_has_no_fixed_error_text()
    {
        var sources = Sources("Modules", path => path.Contains(".Application/") && !path.Contains(InternalValidator)).ToList();

        Assert.NotEmpty(sources);
        Assert.Empty(sources.SelectMany(file => FixedText().Matches(file.Text).Select(match => $"{file.Name}: {match.Value}")));
    }

    /// <summary>A rule without a message would answer the default text of the library.</summary>
    [Fact]
    public void Every_validation_rule_has_a_localized_message()
    {
        var texts = ApiErrorCatalogs.All.SelectMany(catalog => catalog.Messages)
            .Select(message => message.Resources.GetString(message.Key)!.Split('{')[0]).ToList();
        var validators = ApplicationAssemblies()
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => !type.IsAbstract && typeof(IValidator).IsAssignableFrom(type) && !type.Name.StartsWith(InternalValidator))
            .ToList();

        var missing =
            from type in validators
            let validator = (IValidator)Activator.CreateInstance(type)!
            from rule in validator.CreateDescriptor().Rules
            from component in rule.Components
            where component.Validator is not IChildValidatorAdaptor
            let message = component.GetUnformattedErrorMessage()
            where !texts.Any(text => message.StartsWith(text, StringComparison.Ordinal))
            select $"{type.Name}.{rule.PropertyName}: {message}";

        Assert.True(validators.Count > 20, $"Only {validators.Count} validators were found.");
        Assert.Empty(missing);
    }

    private static IEnumerable<Assembly> ApplicationAssemblies()
        => Directory.EnumerateFiles(AppContext.BaseDirectory, "Estudaki.Modules.*.Application.dll").Select(Assembly.LoadFrom);
}
