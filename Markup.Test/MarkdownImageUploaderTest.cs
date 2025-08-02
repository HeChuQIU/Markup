using Markup;
using Markup.Interface;
using Moq;
using System.Security.Cryptography;

namespace Markup.Test;

[TestFixture]
[TestOf(typeof(MarkdownImageUploader))]
public class MarkdownImageUploaderTest
{
    private Mock<IOssProvider> _ossProviderMock;
    private MarkdownImageUploader _uploader;

    [SetUp]
    public void Setup()
    {
        _ossProviderMock = new Mock<IOssProvider>();
        _ossProviderMock.Setup(x => x.UploadFileAsync(It.IsAny<string>()))
            .ReturnsAsync((string path) => $"https://oss.example.com/{GenerateRandomString()}/{Path.GetFileName(path)}");
        _uploader = new MarkdownImageUploader(_ossProviderMock.Object,"");
    }

    private static string GenerateRandomString()
    {
        using var rng = RandomNumberGenerator.Create();
        var bytes = new byte[8];
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes).Replace("/", "_").Replace("+", "-");
    }

    [Test]
    public void MultipleImagesAreReplacedTest()
    {
        const string markdown = "![alt1](img1.png)\n![alt2](img2.png)";
        var result = _uploader.UploadImage(markdown);
        Assert.That(result, Does.StartWith("![alt1](https://oss.example.com/"));
        Assert.That(result, Does.Contain("\n![alt2](https://oss.example.com/"));
        _ossProviderMock.Verify(x => x.UploadFileAsync(It.IsAny<string>()), Times.Exactly(2));
    }

    [Test]
    public void SameImageOnlyUploadOnceTest()
    {
        const string markdown = "![alt1](same.png)\n![alt2](same.png)";
        var result = _uploader.UploadImage(markdown);

        var lines = result.Split('\n');
        var url1 = ExtractUrlFromMarkdownImage(lines[0]);
        var url2 = ExtractUrlFromMarkdownImage(lines[1]);

        Assert.That(url1, Is.EqualTo(url2));
        _ossProviderMock.Verify(x => x.UploadFileAsync("same.png"), Times.Once);
    }

    private static string ExtractUrlFromMarkdownImage(string markdownImage)
    {
        var start = markdownImage.IndexOf("](", StringComparison.Ordinal) + 2;
        var end = markdownImage.IndexOf(')');
        return markdownImage[start..end];
    }

    [Test]
    public void NonImageLinksAreNotReplacedTest()
    {
        const string markdown = "[not an image](file.txt)";
        var result = _uploader.UploadImage(markdown);
        Assert.That(result, Is.EqualTo(markdown));
        _ossProviderMock.Verify(x => x.UploadFileAsync(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void EmptyMarkdownReturnsEmptyStringTest()
    {
        var result = _uploader.UploadImage("");
        Assert.That(result, Is.EqualTo(""));
        _ossProviderMock.Verify(x => x.UploadFileAsync(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void NullMarkdownThrowsExceptionTest()
    {
        Assert.Throws<ArgumentNullException>(() => _uploader.UploadImage(null!));
    }
}