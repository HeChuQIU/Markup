using Markdig;
using Markdig.Renderers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Markup.Interface;
using System.Collections.Concurrent;

namespace Markup;

public class OssImageProcessorExtension(IOssProvider uploader, string markdownFilePath) : IMarkdownExtension
{
    private readonly ConcurrentDictionary<string, string> _uploadedImages = new();

    public event EventHandler<ImageUploadSuccessEventArgs>? ImageUploadSuccess;
    public event EventHandler<ImageUploadFailedEventArgs>? ImageUploadFailed;

    public void Setup(MarkdownPipelineBuilder pipeline)
    {
        pipeline.DocumentProcessed += async document =>
        {
            await ProcessDocument(document);
        };
    }

    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
    {
        if (renderer is HtmlRenderer htmlRenderer)
        {
            htmlRenderer.ObjectWriteBefore += async (_, obj) =>
            {
                if (obj is MarkdownDocument document)
                {
                    await ProcessDocument(document);
                }
            };
        }
    }

    private async Task ProcessDocument(MarkdownDocument document)
    {
        foreach (var block in document)
        {
            if (block is ParagraphBlock paragraph)
            {
                await ProcessContainer(paragraph.Inline!);
            }
        }
    }

    private async Task ProcessContainer(ContainerInline container)
    {
        var current = container.FirstChild;
        while (current != null)
        {
            if (current is LinkInline { IsImage: true } link)
            {
                await ProcessImageLink(link);
            }

            if (current is ContainerInline childContainer)
            {
                await ProcessContainer(childContainer);
            }

            current = current.NextSibling;
        }
    }

    private async Task ProcessImageLink(LinkInline imageLink)
    {
        var localPath = imageLink.Url ?? "";
        if (Path.IsPathRooted(localPath) == false)
        {
            var markdownDir = Path.GetDirectoryName(markdownFilePath) ?? string.Empty;
            localPath = Path.GetFullPath(Path.Combine(markdownDir, localPath));
        }

        if (!Path.Exists(localPath))
        {
            return;
        }

        if (_uploadedImages.TryGetValue(localPath, out var cachedUrl))
        {
            imageLink.Url = cachedUrl;
            OnImageUploadSuccess(localPath, cachedUrl);
        }
        else
        {
            try
            {
                var ossUrl = await uploader.UploadFileAsync(localPath);
                _uploadedImages.TryAdd(localPath, ossUrl);
                imageLink.Url = ossUrl;
                OnImageUploadSuccess(localPath, ossUrl);
            }
            catch (Exception ex)
            {
                OnImageUploadFailed(localPath, ex.Message);
            }
        }
    }

    private static bool IsLocalPath(string path)
    {
        return !Uri.TryCreate(path, UriKind.Absolute, out var uri)
               || !uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase)
               || !uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase);
    }

    private void OnImageUploadSuccess(string localPath, string url)
    {
        ImageUploadSuccess?.Invoke(this, new ImageUploadSuccessEventArgs(localPath, url));
    }

    private void OnImageUploadFailed(string localPath, string error)
    {
        ImageUploadFailed?.Invoke(this, new ImageUploadFailedEventArgs(localPath, error));
    }
}

public class ImageUploadSuccessEventArgs(string localPath, string url) : EventArgs
{
    public string LocalPath
    {
        get;
    } = localPath;

    public string Url
    {
        get;
    } = url;
}

public class ImageUploadFailedEventArgs(string localPath, string error) : EventArgs
{
    public string LocalPath
    {
        get;
    } = localPath;

    public string Error
    {
        get;
    } = error;
}