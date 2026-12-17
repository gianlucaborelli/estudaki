using Estudaki.Commons.Core.CQRS;

namespace Estudaki.Modules.Questions.Application.Commands;

public record PublishPublicNoticeCommand(string PublicNoticeId) : ICommand<PublishPublicNoticeResult>;

/// <param name="Found">O edital existe.</param>
/// <param name="QuestionCount">Questões publicadas junto com o edital.</param>
/// <param name="IndexNowQueued">O aviso ao IndexNow foi enfileirado; se false, as questões ficam pendentes
/// e podem ser reenviadas pelo Backoffice.</param>
public sealed record PublishPublicNoticeResult(bool Found, int QuestionCount, bool IndexNowQueued);
