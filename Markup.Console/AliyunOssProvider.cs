using Aliyun.OSS;
using Aliyun.OSS.Common;
using Markup.Attribute;
using Markup.Interface;

namespace Markup.Console;

public class AliyunOssProvider : IOssProvider
{
    private readonly OssClient _client;
    private readonly string _endpoint;
    private readonly string _bucketName;
    private readonly string _region;

    public AliyunOssProvider([FromEnv("ACCESS_KEY_ID")] string accessKeyId,
        [FromEnv("ACCESS_KEY_SECRET")] string accessKeySecret,
        [FromCmd("bucket-name")] string bucketName,
        [FromCmd("region")] string region)
    {
        var endpoint = $"https://oss-{region}.aliyuncs.com/";

        var conf = new ClientConfiguration
        {
            SignatureVersion = SignatureVersion.V4
        };

        _client = new OssClient(endpoint, accessKeyId, accessKeySecret, conf);
        _client.SetRegion(region);

        _endpoint = endpoint;
        _bucketName = bucketName;
        _region = region;
    }

    public string Name => "AliyunOss";

    public Task<string> UploadFileAsync(string filePath)
    {
        var objectName = Guid.NewGuid().ToString("D");

        var result = _client.PutObject(_bucketName, objectName, filePath);
        return Task.FromResult($"https://{_bucketName}.oss-{_region}.aliyuncs.com/{objectName}");
    }
}