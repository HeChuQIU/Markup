using System.CommandLine;
using Markup;
using Markup.Attribute;
using Markup.Interface;

var targetAssemblies = new[] { "Markup.Console" };
var builtInProvidersType = AppDomain.CurrentDomain.GetAssemblies()
    .Where(a => targetAssemblies.Contains(a.GetName().Name))
    .SelectMany(a => a.GetTypes())
    .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IOssProvider).IsAssignableFrom(t)).ToList();
var builtInProvidersName = builtInProvidersType
    .Select(t => t.Name.Replace("OssProvider", ""))
    .ToList();

string[] ossProvidersName = [..builtInProvidersName];

Option<string> ossProviderOption = new("--oss-provider", "-op")
{
    Description = "对象存储服务"
};

Option<FileInfo> inputOption = new("--input", "-i")
{
    Description = "输入文件路径",
    Required = true
};

Option<FileInfo> outputOption = new("--output", "-o")
{
    Description = "输出文件路径"
};

RootCommand rootCommand = new("Sample app for System.CommandLine");
rootCommand.Options.Add(ossProviderOption);
rootCommand.Options.Add(inputOption);
rootCommand.Options.Add(outputOption);

var parseResult = rootCommand.Parse(args);

var importantErrors = parseResult.Errors
    .Where(e => !e.Message.Contains("Unrecognized command or argument"))
    .ToList();

if (importantErrors.Count > 0)
{
    Console.WriteLine("错误: " + string.Join(", ", importantErrors.Select(e => e.Message)));
    return;
}

if (!ossProvidersName.Contains(parseResult.GetValue(ossProviderOption)))
{
    Console.WriteLine("错误: 无效的对象存储服务。可选值: " + string.Join(", ", builtInProvidersName));
    return;
}

Console.WriteLine($"已选择对象存储服务: {parseResult.GetValue(ossProviderOption)}");

var selectedProviderName = parseResult.GetValue(ossProviderOption);
var providerType = builtInProvidersType.First(t =>
    t.Name.Equals($"{selectedProviderName}OssProvider", StringComparison.OrdinalIgnoreCase));

var constructor = providerType.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
var parameters = constructor.GetParameters();

var paramValues = new List<string>();

var missingParams = new List<string>();
var missingEnvs = new List<string>();

List<(FromCmdAttribute, Option<string>)> cmdAttrs = [];
foreach (var param in parameters)
{
    var fromCmdAttr = param.GetCustomAttributes(typeof(FromCmdAttribute), false).FirstOrDefault() as FromCmdAttribute;
    var fromEnvAttr = param.GetCustomAttributes(typeof(FromEnvAttribute), false).FirstOrDefault() as FromEnvAttribute;

    if (fromCmdAttr != null)
    {
        var option = new Option<string>($"--{fromCmdAttr.OptionName}");
        rootCommand.Options.Add(option);
        cmdAttrs.Add((fromCmdAttr, option));
    }
    else if (fromEnvAttr != null)
    {
        var value = Environment.GetEnvironmentVariable(fromEnvAttr.VarName);
        if (value == null)
        {
            missingEnvs.Add($"{fromEnvAttr.VarName} ({fromEnvAttr.Description})");
        }

        paramValues.Add(value);
    }
}

parseResult = rootCommand.Parse(args);
foreach (var (fromCmdAttr, option) in cmdAttrs)
{
    var value = parseResult.GetValue(option);
    if (value == null)
    {
        missingParams.Add($"--{fromCmdAttr.OptionName} ({fromCmdAttr.Description})");
    }

    paramValues.Add(value);
}

if (missingParams.Count > 0 || missingEnvs.Count > 0)
{
    var errorMessage = new System.Text.StringBuilder();
    errorMessage.AppendLine("错误: 缺少以下参数和环境变量:");

    if (missingParams.Count > 0)
    {
        errorMessage.AppendLine("缺少命令行参数:");
        foreach (var param in missingParams)
        {
            errorMessage.AppendLine($"  {param}");
        }
    }

    if (missingEnvs.Count > 0)
    {
        errorMessage.AppendLine("缺少环境变量:");
        foreach (var env in missingEnvs)
        {
            errorMessage.AppendLine($"  {env}");
        }
    }

    Console.WriteLine(errorMessage.ToString());
    return;
}

var provider = (IOssProvider)Activator.CreateInstance(providerType, paramValues.ToArray())!;

var inputFile = parseResult.GetRequiredValue(inputOption);
var inputFileName = inputFile.Name;
var outputFile = parseResult.GetValue(outputOption) ??
                 new FileInfo(inputFile.FullName.Replace(inputFileName,
                     $"{Path.GetFileNameWithoutExtension(inputFileName)}-markup.md"));

var uploader = new MarkdownImageUploader(provider, inputFile.FullName);
uploader.ImageUploadSuccess += (sender, args) =>
{
    Console.WriteLine($"{args.LocalPath} -> {args.Url}");
};
uploader.ImageUploadFailed += (sender, args) =>
{
    Console.WriteLine($"上传失败: {args.LocalPath} - {args.Error}");
};
var markdownContent = await File.ReadAllTextAsync(inputFile.FullName);
var result = uploader.UploadImage(markdownContent);
await File.WriteAllTextAsync(outputFile.FullName, result);