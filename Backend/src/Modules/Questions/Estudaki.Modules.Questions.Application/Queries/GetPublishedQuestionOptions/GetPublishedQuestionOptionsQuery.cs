using Estudaki.Commons.Core.CQRS;

namespace Estudaki.Modules.Questions.Application.Queries.GetPublishedQuestionOptions;

/// <summary>
/// Alternativas de uma questão publicada; null se a questão não existir ou não estiver publicada.
/// Consulta leve (um documento) usada para validar eventos de analytics.
/// </summary>
public sealed record GetPublishedQuestionOptionsQuery(string QuestionId) : IQuery<IReadOnlyList<string>?>;
