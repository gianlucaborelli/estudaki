using System.Security.Cryptography;
using System.Text;

namespace Estudaki.Modules.Ai.Domain.Entities;

/// <summary>
/// Identifier of a prompt text. Consultations and prompt versions use the same hash, which is what
/// links a consultation to the version it used (#42, FR-008).
/// </summary>
public static class PromptHash
{
    /// <summary>Lowercase hex SHA-256 of the UTF-8 text, exactly as it is (line breaks included).</summary>
    public static string Compute(string text)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
