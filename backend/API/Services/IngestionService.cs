using System.Net;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace API.Services;

public class IngestionService(IHttpClientFactory httpClientFactory)
{
    public async Task<(string text, string? title)> FetchUrlAsync(string url)
    {
        var client = httpClientFactory.CreateClient();
        using var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        return (ExtractText(html), ExtractTitle(html));
    }

    public string NormalizeText(string text) =>
        Regex.Replace(text, @"\s+", " ").Trim();

    private static string ExtractText(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var nodes = doc.DocumentNode.SelectNodes("//script|//style");
        if (nodes != null)
            foreach (var node in nodes)
                node.Remove();

        var text = doc.DocumentNode.InnerText;
        text = WebUtility.HtmlDecode(text);
        return Regex.Replace(text, @"\s+", " ").Trim();
    }

    private static string? ExtractTitle(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        return doc.DocumentNode.SelectSingleNode("//title")?.InnerText?.Trim();
    }
}
