using System.ComponentModel.DataAnnotations;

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
    public string Rid { get; set; } = "";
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
    public List<SongRow> Songs { get; set; } = new();
    public List<PlaylistOption> Playlists { get; set; } = new();
}
