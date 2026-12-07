using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace musliquary.Models;

public class PlaylistSummary
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public long SongCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PlaylistForm
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(500)]
    public string? Description { get; set; }
}

public class PlaylistSongRow
{
    public string Rid { get; set; } = "";
    public int Position { get; set; }
    public string Title { get; set; } = "";
    public string Isrc { get; set; } = "";
    public string Artists { get; set; } = "";
}

public class PlaylistDetails
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public List<PlaylistSongRow> Songs { get; set; } = new();
}

public class SongRow
{
    [JsonPropertyName("id")]
    public string Rid { get; set; } = "";

    [JsonPropertyName("isrcs")]
    public List<string> IsrcList {get; set;} = new();

    public string Title { get; set; } = "";
    public string Isrc { get; set; } = "";


    public string Country { get; set; } = "";
    public string Artists { get; set; } = "";
    public bool Liked { get; set; }
}

public class PlaylistOption
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class SongsViewModel
{
    public string Query { get; set; } = "";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public long TotalCount { get; set; }
    public List<SongRow> Songs { get; set; } = new();
    public List<PlaylistOption> Playlists { get; set; } = new();
}

public class ArtistLikeCount
{
    public string Name { get; set; } = "";
    public long Likes { get; set; }
}

public class AnalyticsViewModel
{
    public long Playlists { get; set; }
    public long PlaylistSongs { get; set; }
    public long LikedSongs { get; set; }
    public List<ArtistLikeCount> TopArtists { get; set; } = new();
    public string? TopGenre { get; set; }
    public string? TopLocation { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Represents an artist or band in the music database.
/// </summary>
public class MusicMakers
{
    public string mid { get; set; } = "";

    public string name { get; set; } = "";

    public string country { get; set; } = "";

}

/// <summary>
/// Represents an artist in the music database, follows inheritance
/// from the MusicMakers class.
/// </summary>
public class Artist: MusicMakers
{
    public string? gender { get; set; }

    public DateOnly? birthdate { get; set; }

}

/// <summary>
/// Represents a band in the music database, follows inheritance
/// from the MusicMakers class.
/// </summary>
public class Band: MusicMakers
{
    public DateOnly? formationDate { get; set; }

}
