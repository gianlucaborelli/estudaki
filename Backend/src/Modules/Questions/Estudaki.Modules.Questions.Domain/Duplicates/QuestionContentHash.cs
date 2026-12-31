using System.Security.Cryptography;
using System.Text.Json;
using Estudaki.Modules.Questions.Domain.Entities;

namespace Estudaki.Modules.Questions.Domain.Duplicates;

/// <summary>
/// Identifies the text of a question, so that a unification is refused when it changed after being
/// checked. The answer key is left out: setting it does not change what was checked (research R11).
/// </summary>
public static class QuestionContentHash
{
    public static string Of(Question question)
        => Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new[] { question.Type, question.Statement }
                .Concat((question.Choices ?? []).SelectMany(choice => new[] { choice.Option, choice.Explanation })))));
}
