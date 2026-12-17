namespace Estudaki.Modules.Questions.Domain.ValueObjects;

/// <summary>
/// Situação do aviso de uma questão publicada ao IndexNow. Ausente (null) quando nunca foi solicitado.
/// </summary>
public static class IndexNowStatus
{
    public const string Pending = "pending";
    public const string Submitted = "submitted";
    public const string Failed = "failed";
}
