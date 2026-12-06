using System.Text.Json;
using System.Text.Json.Serialization;
public class MiniArtist
{
    [JsonPropertyName("artist_mbid")]
    public string? Mid{get; set;}

}


public class TagDot
{
    
    public string name {get; set;} = "";
    public int count {get; set;}

}

public class SongDot
{
    [JsonPropertyName("id")]
    public string rid {get; set;} = "";

    [JsonPropertyName("title")]
    public string name {get; set;} = "";

    [JsonPropertyName("first-release-date")]
    public string? releaseDate {get; set;}

    [JsonPropertyName("isrcs")]
    public List<string>? isrcs {get; set;}

    [JsonPropertyName("tags")]
    public List<TagDot>? tags {get; set;}
}

public class GenreDot
{
    [JsonPropertyName("id")]
    public string gid {get; set;}

    [JsonPropertyName("name")]
    public string name {get; set;}

}

public class MusicMakersDOT
{
    [JsonPropertyName("id")]
    public string mid { get; set; } = "";

    [JsonPropertyName("name")]
    public string? name { get; set; } = "";

    [JsonPropertyName("country")]
    public string? country { get; set; } = "";

    [JsonPropertyName("type")]
    public string? type {get; set;}

    [JsonPropertyName("begin")]
    public DateOnly? date {get; set;}

    [JsonPropertyName("gender")]
    public string? gender {get; set;}

}