using Estudaki.Modules.Questions.Domain.Entities;
using Estudaki.Modules.Questions.Domain.ValueObjects;
using MongoDB.Bson;

namespace Estudaki.Modules.Questions.Tests;

internal static class QuestionBuilder
{
    public static Question Build(bool isPublished) => new()
    {
        Id = ObjectId.GenerateNewId().ToString(),
        IsPublished = isPublished,
        MainArea = "Direito Penal",
        Statement = "<p>Statement</p>",
        Choices =
        [
            new Choice { Option = "A", Explanation = "First", IsCorrect = true },
            new Choice { Option = "B", Explanation = "Second", IsCorrect = false }
        ],
        Exams =
        [
            new QuestionExam
            {
                ExamId = ObjectId.GenerateNewId().ToString(),
                PublicNoticeId = ObjectId.GenerateNewId().ToString(),
                QuestionNumber = 1,
                Year = 2026
            }
        ]
    };
}
