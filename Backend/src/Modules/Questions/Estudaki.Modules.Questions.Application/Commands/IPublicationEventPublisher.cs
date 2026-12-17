namespace Estudaki.Modules.Questions.Application.Commands;

public interface IPublicationEventPublisher
{
    /// <summary>Enfileira o aviso ao IndexNow de um lote de questões. Lança exceção se a fila estiver indisponível.</summary>
    Task RequestIndexNowAsync(IReadOnlyList<string> questionIds, CancellationToken cancellationToken);
}
