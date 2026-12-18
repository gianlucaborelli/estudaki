using Estudaki.Commons.Core.CQRS;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Queries.GetImageListByPublicNoticeId;
using Estudaki.Modules.Questions.Application.Queries.GetPublicNoticeById;
using Estudaki.Modules.Questions.Application.Queries.GetPublicNoticeList;
using Estudaki.Modules.Questions.Application.Queries.GetQuestionsByExamId;
using Estudaki.Modules.Questions.Application.Queries.GetQuestionSupportsByPublicNoticeId;
using Estudaki.Modules.Questions.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;

namespace Estudaki.Api.Controllers.Backoffice;

[Controller]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Backoffice")]
public class ExamsController(ICommandDispatcher commandDispatcher, IQueryDispatcher queryDispatcher) : ControllerBase
{
    private readonly ICommandDispatcher _commandDispatcher = commandDispatcher;
    private readonly IQueryDispatcher _queryDispatcher = queryDispatcher;

    /// <summary>
    /// Publica o edital e todas as suas questões; o aviso ao IndexNow é enfileirado em seguida.
    /// <c>indexNowQueued = false</c> indica que a fila estava indisponível: as questões ficam publicadas
    /// com aviso pendente e podem ser reenviadas individualmente.
    /// </summary>
    [HttpPost("{publicNoticeId}/publication")]
    [ProducesResponseType<PublishPublicNoticeResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PublishPublicNotice([FromRoute] string publicNoticeId, CancellationToken cancellationToken)
    {
        if (!ObjectId.TryParse(publicNoticeId, out _)) return NotFound();
        var result = await _commandDispatcher.DispatchAsync<PublishPublicNoticeCommand, PublishPublicNoticeResult>(
            new PublishPublicNoticeCommand(publicNoticeId), cancellationToken);
        return result.Found
            ? Accepted(new PublishPublicNoticeResponse(result.QuestionCount, result.IndexNowQueued))
            : NotFound();
    }

    /// <summary>
    /// Publica (se preciso) a questão de um edital já publicado e reenvia o aviso ao IndexNow.
    /// </summary>
    [HttpPost("{publicNoticeId}/questions/{questionId}/indexnow")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> ResubmitQuestionToIndexNow(
        [FromRoute] string publicNoticeId,
        [FromRoute] string questionId,
        CancellationToken cancellationToken)
    {
        if (!ObjectId.TryParse(questionId, out _)) return NotFound();
        var result = await _commandDispatcher.DispatchAsync<ResubmitQuestionToIndexNowCommand, ResubmitQuestionToIndexNowResult>(
            new ResubmitQuestionToIndexNowCommand(questionId), cancellationToken);
        return result switch
        {
            ResubmitQuestionToIndexNowResult.Queued => Accepted(),
            ResubmitQuestionToIndexNowResult.NotFound => NotFound(),
            ResubmitQuestionToIndexNowResult.NoticeNotPublished =>
                Conflict("O edital da questão ainda não foi publicado."),
            ResubmitQuestionToIndexNowResult.AlreadySubmitted =>
                Conflict("O IndexNow já confirmou o recebimento desta questão."),
            _ => StatusCode(StatusCodes.Status503ServiceUnavailable,
                "A questão foi publicada, mas a fila do IndexNow está indisponível. Tente novamente mais tarde.")
        };
    }

    [HttpGet]
    public async Task<IActionResult> GetPublicNotices([FromQuery] GetPublicNoticeListQuery query)
    {       
        var result = await _queryDispatcher.DispatchAsync<GetPublicNoticeListQuery, PagedResult<PublicNoticeDto>>(query);
        return Ok(result);
    }

    [HttpGet("{publicNoticeId}")]
    public async Task<IActionResult> GetPublicNoticeById([FromRoute] string publicNoticeId)
    {
        var query = new GetPublicNoticeByIdQuery(publicNoticeId);
        var result = await _queryDispatcher.DispatchAsync<GetPublicNoticeByIdQuery, PublicNoticeDto?>(query);
        if(result is null)
        {
            return NotFound();
        }
        return Ok(result);
    }
    
    [HttpGet("{publicNoticeId}/contents/images")]
    public async Task<IActionResult> GetImagensFromPublicNoticeId([FromRoute] string publicNoticeId)
    {
        var query = new GetImageListByPublicNoticeIdQuery(publicNoticeId);
        var result = await _queryDispatcher.DispatchAsync<GetImageListByPublicNoticeIdQuery, List<string>>(query);        
        return Ok(result);
    }

    [HttpPost("{publicNoticeId}/contents/images")]
    public async Task<IActionResult> UploadImagensFromPublicNoticeId([FromRoute] string publicNoticeId, [FromForm] IFormFile file)
    {        
        var command = new UploadQuestionImagesCommand(file, publicNoticeId);
        var result = await _commandDispatcher.DispatchAsync<UploadQuestionImagesCommand, CommandResult>(command);
        if (!result.Success)
            return BadRequest(result.ValidationResult.Errors.Select(error => error.ErrorMessage));
        return Ok(result.Data);
    }

    [HttpGet("{publicNoticeId}/contents/questions-support")]
    public async Task<IActionResult> GetQuestionSupportByPublicNoticeId([FromRoute]string publicNoticeId, [FromQuery]GetQuestionSupportsByPublicNoticeIdQuery query)
    {
        query = query with
        {
            PublicNoticeId = publicNoticeId
        };
        var result = await _queryDispatcher.DispatchAsync<GetQuestionSupportsByPublicNoticeIdQuery, PagedResult<QuestionSupportDto>>(query);
        return Ok(result);
    }

    [HttpPost("{publicNoticeId}/contents/questions-support")]
    public async Task<IActionResult> CreateQuestionSupport(
        [FromRoute] string publicNoticeId,
        [FromBody] CreateQuestionSupportCommand command)
    {
        command = command with
        {
            PublicNoticeId = publicNoticeId
        };
        var result = await _commandDispatcher.DispatchAsync<CreateQuestionSupportCommand, CommandResult>(command);
        return Ok(result);
    }

    [HttpPatch("{publicNoticeId}/contents/questions-support")]
    public async Task<IActionResult> UpdateQuestionSupport(
        [FromRoute] string publicNoticeId,
        [FromBody] UpdateQuestionSupportCommand command)
    {       
        var result = await _commandDispatcher.DispatchAsync<UpdateQuestionSupportCommand, CommandResult>(command);
        return Ok(result);
    }

    [HttpGet("{publicNoticeId}/exams/{examId}/questions")]
    public async Task<IActionResult> GetQuestionsByExamId([FromRoute] string publicNoticeId, [FromRoute] string examId, [FromQuery] GetQuestionsByExamIdQuery query)
    {
        query = query with
        {
            ExamId = examId
        };
        var result = await _queryDispatcher.DispatchAsync<GetQuestionsByExamIdQuery, PagedResult<QuestionDto>>(query);        
        return Ok(result);
    }

    [HttpPost("{publicNoticeId}/exams/{examId}/questions")]
    public async Task<IActionResult> CreateQuestion(
        [FromRoute] string publicNoticeId, 
        [FromRoute] string examId, 
        [FromBody] CreateQuestionCommand command)
    {        
        command.Question.PublicNoticeId = publicNoticeId;
        command.Question.ExamId = examId;

        var result = await _commandDispatcher.DispatchAsync<CreateQuestionCommand, CommandResult>(command);
        return Ok(result);
    }

    [HttpPost("{publicNoticeId}/exams/{examId}/contents/exam-files")]
    // Two PDFs of up to 25 MB each, plus the multipart overhead.
    [RequestSizeLimit(60 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 60 * 1024 * 1024)]
    public async Task<IActionResult> UploadExamFiles(
        [FromRoute] string publicNoticeId,
        [FromRoute] string examId,
        [FromForm] UploadExamFilesCommand command)
    {
        command = command with
        {
            publicNoticeId = publicNoticeId,
            examId = examId
        };

        var result = await _commandDispatcher.DispatchAsync<UploadExamFilesCommand, CommandResult>(command);
        if (!result.Success)
            return BadRequest(result.ValidationResult.Errors.Select(error => error.ErrorMessage));
        return Ok(result);
    }

    [HttpPatch("{publicNoticeId}/exams/{examId}/questions/{questionId}")]
    public async Task<IActionResult> UpdateQuestion(
        [FromRoute] string publicNoticeId,
        [FromRoute] string examId,
        [FromRoute] string questionId,
        [FromBody] UpdateQuestionCommand command)
    {
        var result = await _commandDispatcher.DispatchAsync<UpdateQuestionCommand, CommandResult>(command);
        return Ok(result);
    }
}

public sealed record PublishPublicNoticeResponse(int QuestionCount, bool IndexNowQueued);
