using System.Text.Json;
using System.Text.Json.Serialization;
public class MiniArtist
{
    [JsonPropertyName("artist_mbid")]
    public string? Mid{get; set;}

}

public class SongDot
{
    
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