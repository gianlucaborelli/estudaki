using System.Reflection;
using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Modules.Questions.Domain.ValueObjects;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>The AI module cannot reference the exam categories: this keeps its list equal to them (#49, research R5).</summary>
public class AiConsultationCategoriesTests
{
    [Fact]
    public void Question_review_categories_are_the_exam_categories()
    {
        var examCategories = typeof(ExamCategories).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!);

        Assert.Equal(examCategories.Order(StringComparer.Ordinal),
            AiConsultationPrompts.Categories(AiConsultationType.QuestionReview).Order(StringComparer.Ordinal));
    }
}
