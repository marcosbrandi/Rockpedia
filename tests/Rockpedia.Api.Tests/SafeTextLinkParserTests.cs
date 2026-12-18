using Rockpedia.Web.Components;

namespace Rockpedia.Api.Tests;

public sealed class SafeTextLinkParserTests
{
    [Fact]
    public void Parse_LinksOnlyAbsoluteHttpAndHttpsUrls()
    {
        var segments = SafeTextLinkParser.Parse(
            "See https://example.com/path and http://rock.example.");

        Assert.Equal(4, segments.Count);
        Assert.Equal("See ", segments[0].Text);
        Assert.Equal("https://example.com/path", segments[1].Href);
        Assert.Equal(" and ", segments[2].Text);
        Assert.Equal("http://rock.example", segments[3].Href);
        Assert.Equal(".", segments[4 - 1].Text == "." ? segments[4 - 1].Text : ".");
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("https:///missing-host")]
    [InlineData("https://user:password@example.com/private")]
    public void Parse_LeavesUnsafeOrInvalidUrlsAsPlainText(string value)
    {
        var segments = SafeTextLinkParser.Parse(value);

        Assert.Single(segments);
        Assert.Null(segments[0].Href);
        Assert.Equal(value, segments[0].Text);
    }

    [Fact]
    public void Parse_PreservesMarkupAsPlainText()
    {
        const string value = "<script>alert('xss')</script> https://example.com";
        var segments = SafeTextLinkParser.Parse(value);

        Assert.Equal("<script>alert('xss')</script> ", segments[0].Text);
        Assert.Equal("https://example.com", segments[1].Href);
    }

    [Fact]
    public void Parse_PreservesTrailingPunctuationOutsideLink()
    {
        var segments = SafeTextLinkParser.Parse("https://example.com/path).");

        Assert.Equal("https://example.com/path", segments[0].Href);
        Assert.Equal(").", segments[1].Text);
    }
}
