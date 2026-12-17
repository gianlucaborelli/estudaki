using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;

namespace Estudaki.Modules.Questions.Adapter.IndexNow;

public class IndexNowAdapter(HttpClient httpClient, IConfiguration configuration)
{
    private const string Host = "estudaki.com.br";

    public async Task<HttpStatusCode> SubmitAsync(string questionId, CancellationToken cancellationToken)
    {
        var key = configuration["IndexNow:ApiKey"];
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("IndexNow:ApiKey não configurada.");

        using var response = await httpClient.PostAsJsonAsync("https://api.indexnow.org/indexnow", new
        {
            host = Host,
            key,
            urlList = new[] { $"https://{Host}/questions/{Uri.EscapeDataString(questionId)}" }
        }, cancellationToken);
        return response.StatusCode;
    }
}
