using Estudaki.Commons.Core.Models;

namespace Estudaki.Modules.Questions.Domain.Common;

public record FilterParameters : PagedQuery
{
    /// <summary>
    /// The public question search is 1-based: an omitted page means the first page.
    /// </summary>
    public FilterParameters()
    {
        Page = 1;
    }

    public string WordKey { get; set; } = string.Empty;
    public int[] Year { get; set; } = [];
    public string[] ExaminerOrganization { get; set; } = [];
    public string[] ContractingOrganization { get; set; } = [];
    public string[] TypeQuestions { get; set; } = [];
    public string[] ExamCategories { get; set; } = [];
    public string[] MainAreas { get; set; } = [];
    public string[] SubAreas { get; set; } = [];
}
