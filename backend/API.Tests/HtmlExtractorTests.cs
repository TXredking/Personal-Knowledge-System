using API.Services;

namespace API.Tests;

public class HtmlExtractorTests
{
    // --- ExtractText ---

    [Fact]
    public void ExtractText_ReturnsVisibleText()
    {
        var html = "<html><body><p>Hello world</p></body></html>";
        Assert.Equal("Hello world", HtmlExtractor.ExtractText(html));
    }

    [Fact]
    public void ExtractText_StripsScriptTags()
    {
        var html = "<html><body><script>alert('x')</script><p>Visible</p></body></html>";
        Assert.Equal("Visible", HtmlExtractor.ExtractText(html));
    }

    [Fact]
    public void ExtractText_StripsStyleTags()
    {
        var html = "<html><head><style>body { color: red; }</style></head><body><p>Styled</p></body></html>";
        Assert.Equal("Styled", HtmlExtractor.ExtractText(html));
    }

    [Fact]
    public void ExtractText_DecodesHtmlEntities()
    {
        var html = "<p>Caf&eacute; &amp; Co</p>";
        Assert.Equal("Café & Co", HtmlExtractor.ExtractText(html));
    }

    [Fact]
    public void ExtractText_CollapsesWhitespace()
    {
        var html = "<p>Too    many   spaces\n\nand newlines</p>";
        Assert.Equal("Too many spaces and newlines", HtmlExtractor.ExtractText(html));
    }

    [Fact]
    public void ExtractText_ReturnsEmpty_WhenBodyIsEmpty()
    {
        var html = "<html><body></body></html>";
        Assert.Equal("", HtmlExtractor.ExtractText(html));
    }

    // --- ExtractTitle ---

    [Fact]
    public void ExtractTitle_ReturnsTitle_WhenPresent()
    {
        var html = "<html><head><title>My Page</title></head><body></body></html>";
        Assert.Equal("My Page", HtmlExtractor.ExtractTitle(html));
    }

    [Fact]
    public void ExtractTitle_ReturnsNull_WhenTitleMissing()
    {
        var html = "<html><head></head><body><p>No title here</p></body></html>";
        Assert.Null(HtmlExtractor.ExtractTitle(html));
    }

    [Fact]
    public void ExtractTitle_TrimsWhitespace()
    {
        var html = "<html><head><title>  Padded Title  </title></head></html>";
        Assert.Equal("Padded Title", HtmlExtractor.ExtractTitle(html));
    }
}
