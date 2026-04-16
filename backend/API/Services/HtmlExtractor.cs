using System.Net;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace API.Services;

internal static class HtmlExtractor
{
    internal static string ExtractText(string html)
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

    internal static string? ExtractTitle(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        return doc.DocumentNode.SelectSingleNode("//title")?.InnerText?.Trim();
    }
}
