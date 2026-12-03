using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MovieRental.Models;

// Document MongoDB : structure variable (étiquettes, spoiler, langue facultatifs)
[BsonIgnoreExtraElements]
public class Review
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;

    [BsonIgnoreIfNull]
    public List<string>? Tags { get; set; }

    [BsonIgnoreIfNull]
    public bool? Spoiler { get; set; }

    [BsonIgnoreIfNull]
    public string? Language { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
