using Estudaki.Commons.Core.Data;
using Estudaki.Commons.Core.Models;
using Estudaki.Modules.Questions.Domain.ValueObjects;

namespace Estudaki.Modules.Questions.Domain.Entities;

[CollectionName("questions")]
public class Question : Entity
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;    
    public bool IsPublished { get; set; } = false;

    /// <summary>
    /// Uma pessoa já revisou a questão. Vale para todos os exames relacionados;
    /// documentos sem este campo são lidos como não revisados.
    /// </summary>
    public bool IsReviewed { get; set; } = false;

    /// <summary>Situação do aviso ao IndexNow (<see cref="ValueObjects.IndexNowStatus"/>); null se nunca solicitado.</summary>
    public string? IndexNowStatus { get; set; }
    public DateTime? IndexNowUpdatedAt { get; set; }
    /// <summary>Último status HTTP devolvido pelo IndexNow (null em falha de rede ou configuração).</summary>
    public int? IndexNowHttpStatus { get; set; }
    public string Type { get; set; } = QuestionType.MultipleChoice;
    public string MainArea { get; set; } = string.Empty;
    public string[] SubAreas { get; set; } = [];
    public List<string>? QuestionSupports { get; set; }
    public string? Statement { get; set; }
    public List<Choice>? Choices { get; set; }

    /// <summary>
    /// Indica se a questão foi anulada em todos os exames onde aparece.
    /// Se anulada, esta propriedade afeta todos os exames relacionados.
    /// </summary>
    public bool IsNullified { get; set; } = false;

    /// <summary>
    /// Informações sobre os exames aos quais esta questão pertence.
    /// Desnormalizado para melhor performance em queries.
    /// </summary>
    public List<QuestionExam> Exams { get; set; } = [];

    /// <summary>Marca (<c>true</c>) ou desmarca (<c>false</c>) a revisão; <c>null</c> mantém como está.</summary>
    public void ApplyReview(bool? reviewed) => IsReviewed = reviewed ?? IsReviewed;

    public static Question Create(
        string type, 
        string mainArea, 
        string[] subAreas, 
        List<string> questionSupports, 
        string statement, 
        List<Choice> choices,
        QuestionExam questionExam)
    {
        return new Question
        {
            CreatedAt = DateTime.UtcNow,
            Type = type,
            MainArea = mainArea,
            SubAreas = subAreas,
            QuestionSupports = questionSupports,
            Statement = statement,
            Choices = choices,
            Exams = new List<QuestionExam> { questionExam }
        };
    }
}










