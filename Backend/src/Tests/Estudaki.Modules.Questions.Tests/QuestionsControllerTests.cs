using Estudaki.Api.Controllers;
using Estudaki.Commons.Core.CQRS;
using Estudaki.Infrastructure.Crosscutting.Errors;
using Estudaki.Modules.Questions.Application.DTOs;
using Estudaki.Modules.Questions.Application.Queries.GetQuestionById;
using Estudaki.Modules.Questions.Application.Queries.SearchQuestions;
using Estudaki.Modules.Questions.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace Estudaki.Modules.Questions.Tests;

/// <summary>
/// Issue #18: invalid input on the public question endpoints must answer 400/404, never 500.
/// </summary>
public class QuestionsControllerTests
{
    private sealed class RecordingQueryDispatcher : IQueryDispatcher
    {
        public List<object> Dispatched { get; } = [];

        public Task<TResult> DispatchAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
            where TQuery : IQuery<TResult>
        {
            Dispatched.Add(query!);

            object? result = query switch
            {
                SearchQuestionsPaginatedQuery => new PagedResult<QuestionDto>(),
                GetQuestionByIdQuery => null,
                _ => throw new NotSupportedException()
            };

            return Task.FromResult((TResult)result!);
        }
    }

    private sealed class UnusedCommandDispatcher : ICommandDispatcher
    {
        public Task DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand => throw new NotSupportedException();

        public Task<TResult> DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand<TResult> => throw new NotSupportedException();
    }

    private readonly RecordingQueryDispatcher _queries = new();
    private readonly QuestionsController _controller;

    public QuestionsControllerTests()
    {
        _controller = new QuestionsController(new UnusedCommandDispatcher(), _queries);
    }

    [Fact]
    public void Search_defaults_to_first_page()
    {
        Assert.Equal(1, new FilterParameters().Page);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Search_with_page_below_one_returns_bad_request(int page)
    {
        var result = await _controller.GetQuestions(new FilterParameters { Page = page });

        var error = Assert.IsType<ApiErrorResult>(result);
        Assert.Equal("validation.failed", error.Definition.Code);
        Assert.Equal(["page"], error.FieldErrors!.Keys);
        Assert.Empty(_queries.Dispatched);
    }

    [Fact]
    public async Task Search_with_valid_page_returns_ok()
    {
        var result = await _controller.GetQuestions(new FilterParameters { Page = 1 });

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task Question_not_found_returns_not_found()
    {
        var result = await _controller.GetQuestionById("abc");

        Assert.Equal("question.not_found", Assert.IsType<ApiErrorResult>(result).Definition.Code);
    }
}
