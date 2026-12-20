namespace Estudaki.Commons.Core.AI;

/// <summary>
/// Structured answer of the agent plus what is needed to audit and bill it: the raw text,
/// the model that answered and the token usage reported by the provider.
/// </summary>
public sealed record AIAgentResult<T>(T Result, string RawText, string? ModelId, long? InputTokens, long? OutputTokens);
