using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using FluentValidation;

namespace Estudaki.Modules.Ai.Application.Consultations;

/// <summary>Runs one AI consultation received from the queue (<see cref="AiConsultationRequested"/>).</summary>
public sealed record RunAiConsultationCommand(
    Guid ConsultationId,
    AiConsultationType Type,
    string Input,
    string? Reference,
    string RequestedBy,
    DateTime RequestedAt,
    string? Category = null) : ICommand
{
    public static RunAiConsultationCommand From(AiConsultationRequested request) => new(
        request.ConsultationId, request.Type, request.Input, request.Reference, request.RequestedBy, request.RequestedAt,
        request.Category);
}

/// <remarks>
/// <c>Category</c> is not validated: an unknown one only means that there are no complements, and refusing
/// it here would leave the caller waiting until the request expires (#49, research R4).
/// </remarks>
public sealed class RunAiConsultationCommandValidator : AbstractValidator<RunAiConsultationCommand>
{
    public RunAiConsultationCommandValidator()
    {
        RuleFor(x => x.ConsultationId).NotEmpty().WithMessage("Consultation id is required.");
        RuleFor(x => x.Type).IsInEnum().WithMessage("Consultation type is invalid.");
        RuleFor(x => x.Input).NotEmpty().WithMessage("Consultation input is required.");
        RuleFor(x => x.RequestedBy).NotEmpty().MaximumLength(120).WithMessage("Requester is required (up to 120 characters).");
        RuleFor(x => x.Reference).MaximumLength(120).WithMessage("Reference must be at most 120 characters long.");
    }
}
