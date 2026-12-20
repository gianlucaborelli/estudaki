using System.Globalization;
using Estudaki.Api.Http;
using Estudaki.Commons.Core.AI.Consultations;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Ai.Application.Usage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Api.Controllers.Backoffice;

/// <summary>AI consultations: token usage per period (#15, US4).</summary>
[ApiController]
[Route("api/ai/consultations")]
[Authorize(Roles = "Admin,Backoffice")]
public sealed class AiConsultationsController(IQueryDispatcher queryDispatcher) : ControllerBase
{
    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>
    /// Usage between two local dates (America/Sao_Paulo, inclusive, at most 366 days), optionally
    /// filtered by consultation type, model and reference (e.g. <c>publicNotice:{id}</c>).
    /// </summary>
    [HttpGet("usage")]
    [ProducesResponseType<AiUsageReport>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsage(
        [FromQuery] string? from,
        [FromQuery] string? to,
        [FromQuery] string? type,
        [FromQuery] string? model,
        [FromQuery] string? reference,
        CancellationToken cancellationToken)
    {
        AiConsultationType? consultationType = null;
        if (!string.IsNullOrWhiteSpace(type))
        {
            if (!Enum.TryParse<AiConsultationType>(type, ignoreCase: false, out var parsed)
                || !Enum.IsDefined(parsed) || int.TryParse(type, out _))
                return ApiProblem.Validation(HttpContext, "type", "Unknown consultation type.");
            consultationType = parsed;
        }

        var report = await queryDispatcher.DispatchAsync<GetAiUsageQuery, AiUsageReport?>(
            new GetAiUsageQuery(ParseDate(from), ParseDate(to), consultationType, model, reference), cancellationToken);

        return report is null
            ? ApiProblem.Result(HttpContext, StatusCodes.Status400BadRequest, "ai_usage.invalid_period",
                "The period is missing, inverted or longer than 366 days.")
            : Ok(report);
    }

    private static DateOnly? ParseDate(string? value)
        => DateOnly.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
}
