using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;

namespace Estudaki.Modules.Questions.Adapter.IndexNow;

public class IndexNowAdapter(HttpClient httpClient, IConfiguration configuration)
{
    private const string Endpoint = "https://api.indexnow.org/indexnow";

    /// <summary>Envia um lote de URLs de questões ao IndexNow e devolve o status HTTP da resposta.</summary>
    /// <exception cref="InvalidOperationException">IndexNow:ApiKey ou IndexNow:Host não configurados.</exception>
    public async Task<HttpStatusCode> SubmitAsync(IReadOnlyCollection<string> questionIds, CancellationToken cancellationToken)
    {
        var key = configuration["IndexNow:ApiKey"];
        var host = configuration["IndexNow:Host"];
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(host))
            throw new InvalidOperationException("IndexNow:ApiKey e IndexNow:Host precisam estar configurados.");

        using var response = await httpClient.PostAsJsonAsync(Endpoint, new
        {
            host,
            key,
            urlList = questionIds.Select(id => $"https://{host}/questions/{Uri.EscapeDataString(id)}").ToArray()
        }, cancellationToken);
        return response.StatusCode;
    }
}
