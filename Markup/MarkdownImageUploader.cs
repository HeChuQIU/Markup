using Markdig;
using Markdig.Renderers.Normalize;
using Markup.Interface;

namespace Markup;

public class MarkdownImageUploader
{
    private readonly OssImageProcessorExtension _imageProcessorExtension;

    private readonly MarkdownPipeline _pipeline;

    public MarkdownImageUploader(IOssProvider ossProvider, string markdownFilePath)
    {
        _imageProcessorExtension = new OssImageProcessorExtension(ossProvider,markdownFilePath);
        _pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().UseYamlFrontMatter().Use(_imageProcessorExtension).Build();

        _imageProcessorExtension.ImageUploadSuccess += (_, args) =>
        {
            ImageUploadSuccess?.Invoke(this, args);
        };
        _imageProcessorExtension.ImageUploadFailed += (_, args) =>
        {
            ImageUploadFailed?.Invoke(this, args);
        };
    }

    public event EventHandler<ImageUploadSuccessEventArgs>? ImageUploadSuccess;
    public event EventHandler<ImageUploadFailedEventArgs>? ImageUploadFailed;

    public string UploadImage(string markdownContent)
    {
        var document = Markdown.Parse(markdownContent, _pipeline);

        using var writer = new StringWriter();
        var renderer = new NormalizeRenderer(writer);
        renderer.Render(document);

        return writer.ToString();
    }
}