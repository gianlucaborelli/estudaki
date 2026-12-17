using Estudaki.Commons.Core.CQRS;

namespace Estudaki.Modules.Questions.Application.Commands;

public record PublishPublicNoticeCommand(string PublicNoticeId) : ICommand<bool>;
