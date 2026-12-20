namespace Estudaki.Commons.Core.AI;

/// <summary>
/// The provider answered, but the answer could not be read as the expected structure.
/// It is a final failure ("invalid response"), not a transient one.
/// </summary>
public sealed class AIResponseFormatException : Exception
{
    public AIResponseFormatException(string message, string rawText, Exception? innerException = null)
        : base(message, innerException)
    {
        RawText = rawText;
    }

    /// <summary>Text returned by the provider.</summary>
    public string RawText { get; }
}
