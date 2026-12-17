namespace Estudaki.Modules.Analytics.Application.Commands;

/// <param name="SessionActive">O evento foi ligado a uma sessão ativa (que foi renovada).</param>
public sealed record EventResult(bool SessionActive);
