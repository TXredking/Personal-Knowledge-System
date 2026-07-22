using System.Text.RegularExpressions;

namespace API.Services;

public class IngestionService(IHttpClientFactory httpClientFactory)
{
    public virtual async Task<(string text, string? title)> FetchUrlAsync(string url)
    {
        // IHttpClientFactory is used so HTTP configuration can be centralized as the app grows.
        var client = httpClientFactory.CreateClient();
        using var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        // The controller receives already-extracted content instead of raw HTML.
        return (HtmlExtractor.ExtractText(html), HtmlExtractor.ExtractTitle(html));
    }

    // Basic whitespace cleanup keeps stored text readable before deeper processing exists.
    public virtual string NormalizeText(string text) =>
        Regex.Replace(text, @"\s+", " ").Trim();
}
