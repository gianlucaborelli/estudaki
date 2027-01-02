using System.Globalization;
using Estudaki.Modules.Ai.Application.Prompts;

namespace Estudaki.Modules.Ai.Tests;

/// <summary>Issue #3: validation messages are for the user, in Portuguese and with the limits.</summary>
public class ValidationMessagesTests
{
    [Fact]
    public void Limits_are_in_the_message_in_the_format_of_the_language()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("pt-BR");

        var result = new SaveAIPromptCommandValidator().Validate(
            new SaveAIPromptCommand("name", new string('a', 50_001), new string('b', 501), null, "ana"));

        Assert.Equal(
            [
                "A descrição deve ter no máximo 500 caracteres.",
                "Não foi possível saber qual versão você alterou. Recarregue a página.",
                "O texto do prompt deve ter no máximo 50.000 caracteres."
            ],
            result.Errors.Select(error => error.ErrorMessage).Order(StringComparer.Ordinal));
    }
}
