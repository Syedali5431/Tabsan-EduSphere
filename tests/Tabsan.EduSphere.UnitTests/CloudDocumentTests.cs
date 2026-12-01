using Tabsan.EduSphere.Domain.Assignments;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>Google and Microsoft document links: which are recognised, their previews and Google's "make a copy".</summary>
public class CloudDocumentTests
{
    [Fact]
    public void GoogleDocuments_HavePreviewsAndCopies()
    {
        var doc = CloudDocument.Recognise("https://docs.google.com/document/d/1AbCdEfGhIjKlMnOp/edit?usp=sharing")!;
        Assert.Equal(("Google", "Document"), (doc.Provider, doc.Kind));
        Assert.Equal("https://docs.google.com/document/d/1AbCdEfGhIjKlMnOp/preview", doc.PreviewUrl);
        Assert.Equal("https://docs.google.com/document/d/1AbCdEfGhIjKlMnOp/copy", doc.CopyUrl);
        Assert.Equal("Spreadsheet", CloudDocument.Recognise("https://docs.google.com/spreadsheets/d/1AbCdEfGhIjKlMnOp/edit#gid=0")!.Kind);
        Assert.Equal("Presentation", CloudDocument.Recognise("https://docs.google.com/presentation/d/1AbCdEfGhIjKlMnOp/edit")!.Kind);
        var file = CloudDocument.Recognise("https://drive.google.com/file/d/1AbCdEfGhIjKlMnOp/view")!;
        Assert.Equal(("File", "https://drive.google.com/file/d/1AbCdEfGhIjKlMnOp/preview", (string?)null), (file.Kind, file.PreviewUrl, file.CopyUrl));
    }

    [Fact]
    public void MicrosoftDocuments_AreRecognised()
    {
        var sp = CloudDocument.Recognise("https://school.sharepoint.com/:w:/s/class/EaBcD?e=xyz")!;
        Assert.Equal(("Microsoft", "Document", "https://school.sharepoint.com/:w:/s/class/EaBcD?e=xyz&action=embedview"), (sp.Provider, sp.Kind, sp.PreviewUrl));
        var od = CloudDocument.Recognise("https://onedrive.live.com/edit?id=ABC&resid=ABC!1&app=Excel")!;
        Assert.Equal(("Spreadsheet", "https://onedrive.live.com/embed?id=ABC&resid=ABC!1&app=Excel"), (od.Kind, od.PreviewUrl));
        Assert.Null(CloudDocument.Recognise("https://1drv.ms/w/s!Abc")!.PreviewUrl); // short links cannot be embedded
    }

    [Fact]
    public void OtherLinks_AreNotDocuments()
    {
        Assert.Null(CloudDocument.Recognise("http://docs.google.com/document/d/1AbCdEfGhIjKlMnOp/edit")); // https only
        Assert.Null(CloudDocument.Recognise("https://docs.google.com.evil.example/document/d/1AbCdEfGhIjKlMnOp"));
        Assert.Null(CloudDocument.Recognise("https://evilsharepoint.com/:w:/x"));
        Assert.Null(CloudDocument.Recognise("javascript:alert(1)"));
        Assert.Null(CloudDocument.Recognise(""));
        var assignment = new Assignment(Guid.NewGuid(), "Essay", null, DateTime.UtcNow.AddDays(7), 10);
        Assert.Throws<ArgumentException>(() => assignment.SetStarterDocument("https://example.com/doc"));
        assignment.SetStarterDocument("https://docs.google.com/document/d/1AbCdEfGhIjKlMnOp/edit");
        Assert.NotNull(assignment.StarterDocumentUrl);
        assignment.SetStarterDocument(" ");
        Assert.Null(assignment.StarterDocumentUrl);
    }
}
