namespace Estudaki.Modules.Questions.Application.DTOs;

public sealed record QuestionChoiceAnalyticsMetadataDto(string? Option, bool IsCorrect);

public sealed record QuestionAnalyticsMetadataDto(
    string QuestionId,
    int? Year,
    string? ExamCategory,
    string? ExaminerOrganization,
    string? ContractingOrganization,
    string? MainArea,
    IReadOnlyList<QuestionChoiceAnalyticsMetadataDto> Choices);
