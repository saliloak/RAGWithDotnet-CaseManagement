using Microsoft.Extensions.VectorData;

namespace IcmChatAPI.Models;

public class IcmChunk
{
    public const int VectorDimension = 384;
    public const string VectorDistanceFunction = DistanceFunction.CosineDistance;

    [VectorStoreKey(StorageName = "key")]
    public required string Key { get; set; }
    [VectorStoreData(StorageName = "content")]
    public required string Content { get; set; }
    [VectorStoreData(StorageName = "context")]
    public string? Context { get; set; }
    [VectorStoreData(StorageName = "documentid")]
    public required string DocumentId { get; set; }
    [VectorStoreVector(Dimensions:VectorDimension)]
    public float[]? Embedding { get; }
}
