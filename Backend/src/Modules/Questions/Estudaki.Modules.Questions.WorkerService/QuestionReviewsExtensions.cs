using Estudaki.Modules.Questions.Application.Reviews;
using Microsoft.Extensions.DependencyInjection;

namespace Estudaki.Modules.Questions.WorkerService;

public static class QuestionReviewsExtensions
{
    /// <summary>
    /// Registers the AI review flow of the questions: the requester that publishes to the AI queue,
    /// the settings, the consumer of the AI completions and the expiration of pending reviews.
    /// </summary>
    public static IServiceCollection AddQuestionReviews(this IServiceCollection services)
    {
        services.AddScoped<IAiConsultationRequester, AiConsultationRequester>();
        services.AddOptions<QuestionReviewOptions>()
            .BindConfiguration(QuestionReviewOptions.SectionName)
            .Validate(options => options.PendingTimeoutMinutes > 0,
                $"{QuestionReviewOptions.SectionName}:PendingTimeoutMinutes must be a positive number.");
        services.AddHostedService<QuestionReviewCompletionWorker>();
        services.AddHostedService<QuestionReviewTimeoutWorker>();
        return services;
    }
}
