namespace Markup.Interface;

public interface IOssProvider
{
    string Name
    {
        get;
    }

    Task<string> UploadFileAsync(string filePath);
}