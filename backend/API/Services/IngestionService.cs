using System.Text.RegularExpressions;

namespace API.Services;

public class IngestionService(IHttpClientFactory httpClientFactory)
{
    public virtual async Task<(string text, string? title)> FetchUrlAsync(string url)
    {
        var client = httpClientFactory.CreateClient();
        using var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        return (HtmlExtractor.ExtractText(html), HtmlExtractor.ExtractTitle(html));
    }

    public virtual string NormalizeText(string text) =>
        Regex.Replace(text, @"\s+", " ").Trim();
}
