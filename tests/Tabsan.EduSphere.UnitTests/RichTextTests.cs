using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// The content editor's HTML: what is kept (formatting, headings, lists, links, tables, pictures, maths), what can never
/// survive (scripts, event handlers, styles, frames, script links, pictures from elsewhere), plain text, and the words-only
/// form used for previews.
/// </summary>
public class RichTextTests
{
    [Theory]
    [InlineData("<p>Hello<script>alert(1)</script> world</p>", "<p>Hello world</p>")]
    [InlineData("<p onclick=\"alert(1)\" style=\"color:red\">x</p>", "<p>x</p>")]
    [InlineData("<img src=x onerror=alert(1)>", "<img>")]
    [InlineData("<a href=\"javascript:alert(1)\">x</a>", "<a>x</a>")]
    [InlineData("<a href=\"java&#x09;script:alert(1)\">x</a>", "<a>x</a>")]
    [InlineData("<a href=\"JaVaScRiPt:alert(1)\">x</a>", "<a>x</a>")]
    [InlineData("<a href=\"data:text/html;base64,PHNjcmlwdD4=\">x</a>", "<a>x</a>")]
    [InlineData("<a href=\"//evil.example/x\">x</a>", "<a>x</a>")]
    [InlineData("<iframe src=\"https://evil.example\"></iframe><p>ok</p>", "<p>ok</p>")]
    [InlineData("<svg><script>alert(1)</script></svg><p>ok</p>", "<p>ok</p>")]
    [InlineData("<p>a<style>body{display:none}</style>b</p>", "<p>ab</p>")]
    [InlineData("<math><mi xlink:href=\"javascript:alert(1)\">x</mi></math>", "<math><mi>x</mi></math>")]
    [InlineData("<p>&lt;script&gt;alert(1)&lt;/script&gt;</p>", "<p>&lt;script&gt;alert(1)&lt;/script&gt;</p>")]
    [InlineData("<p>unclosed <b>bold", "<p>unclosed <b>bold</b></p>")]
    [InlineData("<p>a</b>b</p>", "<p>ab</p>")]
    [InlineData("<p><!-- secret --><b>x</b></p>", "<p><b>x</b></p>")]
    [InlineData("<p title='a\"><script>'>x</p>", "<p title=\"a&quot;&gt;&lt;script&gt;\">x</p>")]
    [InlineData("<IMG SRC=\"https://example.org/a.png\" ALT=\"A cat\">", "<img src=\"https://example.org/a.png\" alt=\"A cat\">")]
    [InlineData("<img src=\"http://example.org/a.png\">", "<img>")]
    [InlineData("<img src=\"/Portal/EditorImage/0d6f\" alt=\"Graph\">", "<img src=\"/Portal/EditorImage/0d6f\" alt=\"Graph\">")]
    [InlineData("<img src=\"/Portal/Logout\">", "<img>")]
    [InlineData("<p class=\"text-center evil\">x</p>", "<p class=\"text-center\">x</p>")]
    [InlineData("<form action=\"/x\"><input name=a><button>Go</button></form>", "")]
    public void Unsafe_html_never_survives(string input, string expected) => Assert.Equal(expected, RichText.Sanitize(input));

    [Fact]
    public void Formatting_tables_links_and_maths_are_kept()
    {
        const string html = "<h2>Fractions</h2><p><strong>Add</strong> <em>them</em>, see <a href=\"https://example.org/x?a=1&amp;b=2\">this page</a>.</p>"
            + "<ul><li>One</li><li>Two</li></ul><ol start=\"3\"><li>Three</li></ol>"
            + "<table class=\"rt-table\"><thead><tr><th scope=\"col\">a</th></tr></thead><tbody><tr><td colspan=\"2\">1</td></tr></tbody></table>"
            + "<p><math display=\"inline\"><mfrac><mn>1</mn><mn>2</mn></mfrac></math></p>";
        var clean = RichText.Sanitize(html);
        Assert.Contains("<h2>Fractions</h2>", clean);
        Assert.Contains("<a href=\"https://example.org/x?a=1&amp;b=2\" target=\"_blank\" rel=\"noopener noreferrer\">this page</a>", clean);
        Assert.Contains("<ol start=\"3\">", clean);
        Assert.Contains("<th scope=\"col\">a</th>", clean);
        Assert.Contains("<td colspan=\"2\">1</td>", clean);
        Assert.Contains("<math display=\"inline\"><mfrac><mn>1</mn><mn>2</mn></mfrac></math>", clean);
        Assert.Equal(clean, RichText.Sanitize(clean)); // cleaning twice changes nothing
    }

    [Fact]
    public void Plain_text_stays_plain_and_is_shown_safely()
    {
        Assert.False(RichText.IsHtml("Read chapter 2. 3 < 4"));
        Assert.Equal("Read chapter 2.", RichText.Clean("  Read chapter 2.  "));
        Assert.Null(RichText.Clean("   "));
        Assert.Equal("<p>Line one<br>Line &lt;two&gt;</p><p>Next</p>", RichText.ToHtml("Line one\nLine <two>\n\nNext"));
        Assert.Equal("<p>Hi &lt;script&gt;</p>", RichText.ToHtml("Hi <script>"));
    }

    [Fact]
    public void Editor_html_is_cleaned_when_stored_and_empty_html_is_nothing()
    {
        Assert.Equal("<p>Hi</p>", RichText.Clean("<p>Hi<script>x</script></p>"));
        Assert.Null(RichText.Clean("<p><br></p>"));
        Assert.Equal("<p><img src=\"https://example.org/a.png\" alt=\"\"></p>", RichText.Clean("<p><img src=\"https://example.org/a.png\" alt=\"\"></p>"));
        Assert.Equal("Title\nOne\nTwo &", RichText.ToPlainText("<h2>Title</h2><ul><li>One</li><li>Two &amp;</li></ul>"));
    }
}
