namespace Estudaki.Modules.Questions.Domain.Common;

/// <param name="Total">Questões vinculadas ao edital.</param>
/// <param name="WithoutIndexNow">Questões cujo aviso ao IndexNow não foi confirmado (pendente, falhou ou nunca solicitado).</param>
public sealed record QuestionPublicationCount(int Total, int WithoutIndexNow);
