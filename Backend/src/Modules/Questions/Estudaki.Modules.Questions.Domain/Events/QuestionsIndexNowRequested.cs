using Estudaki.Commons.Core.Models;

namespace Estudaki.Modules.Questions.Domain.Events;

/// <summary>Pede o aviso ao IndexNow de um lote de questões já publicadas (até 1.000 por lote).</summary>
public class QuestionsIndexNowRequested : Event
{
    public List<string> QuestionIds { get; set; } = [];
}
