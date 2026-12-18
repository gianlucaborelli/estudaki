namespace Estudaki.Commons.Storage.Internal;

/// <summary>Bucket settings, bound from the <c>AwsS3</c> configuration section.</summary>
internal sealed class StorageOptions
{
    public const string SectionName = "AwsS3";

    public string BucketName { get; set; } = string.Empty;

    /// <summary>
    /// S3 endpoint. Kept under the historical name "Region" because the existing configuration
    /// (user-secrets and production environment variables) already uses it as the service URL.
    /// </summary>
    public string Region { get; set; } = string.Empty;

    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Public base URL of the bucket, used to build file URLs.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Optional root folder for keys built from schema/type/id (e.g. "storage").
    /// Empty means keys start at the schema name.
    /// </summary>
    public string RootFolder { get; set; } = string.Empty;
}
