using System.Text.Json.Serialization;
using Estudaki.Commons.Core.Errors;
using FluentValidation.Results;

namespace Estudaki.Commons.Core.CQRS;

public abstract class CommandHandler
{
    protected CommandResult CommandResult { get; set; }

    protected CommandHandler()
    {
        CommandResult = new CommandResult();
    }

    /// <summary>Fails the command with a business error. The first one is the answer of the API.</summary>
    protected void AddError(ErrorDefinition error)
    {
        CommandResult.Error ??= error;
        CommandResult.ValidationResult.Errors.Add(new ValidationFailure(string.Empty, error.Title) { ErrorCode = error.Code });
    }

    /// <summary>Adds an error of a field, for the handlers without a validator.</summary>
    protected void AddValidationError(string property, LocalizedText text)
    {
        CommandResult.ValidationResult.Errors.Add(new ValidationFailure(property, text.Format()));
    }

    protected CommandResult Result()
    {
        return CommandResult;
    }

    protected CommandResult Result(object data)
    {
        CommandResult.Data = data;

        return CommandResult;
    }

    protected void SetValidationResult(ValidationResult validationResult)
    {
        CommandResult.ValidationResult = validationResult;
    }
}

public class CommandResult
{
    public bool Success => !ValidationResult.Errors.Any();

    /// <summary>The business error, when there is one; without it, the failures are of validation.</summary>
    [JsonIgnore]
    public ErrorDefinition? Error { get; internal set; }

    public object? Data { get; internal set; }

    public ValidationResult ValidationResult { get; internal set; } = new();
}
