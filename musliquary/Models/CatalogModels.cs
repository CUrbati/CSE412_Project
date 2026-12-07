using System.ComponentModel.DataAnnotations;

namespace musliquary.Models;

public class MakerRow
{
    public string Mid { get; set; } = "";
    public string Name { get; set; } = "";
    public string Country { get; set; } = "";
    public string Type { get; set; } = "";
    public long SongCount { get; set; }
}

public class MakersViewModel
{
    public string Query { get; set; } = "";
    public List<MakerRow> Makers { get; set; } = new();
}

public class MakerForm
{
    public string? Mid { get; set; }

    [Required, StringLength(255)]
    public string Name { get; set; } = "";

    [StringLength(255)]
    public string? Country { get; set; }

    [Required]
    public string Type { get; set; } = "Artist";

    [StringLength(10)]
    public string? Gender { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? Date { get; set; }
}

public class RelatedMaker
{
    public string Mid { get; set; } = "";
    public string Name { get; set; } = "";
}

public class MakerSong
{
    public string Rid { get; set; } = "";
    public string Title { get; set; } = "";
    public string Isrc { get; set; } = "";
    public string Country { get; set; } = "";
}

public class MakerDetails
{
    public string Mid { get; set; } = "";
    public string Name { get; set; } = "";
    public string Country { get; set; } = "";
    public string Type { get; set; } = "";
    public string? Gender { get; set; }
    public DateOnly? Date { get; set; }
    public List<RelatedMaker> Related { get; set; } = new();
    public List<MakerSong> Songs { get; set; } = new();
}

public class GenreRow
{
    public string Gid { get; set; } = "";
    public string Name { get; set; } = "";
    public long SongCount { get; set; }
}

public class GenresViewModel
{
    public string Query { get; set; } = "";
    public List<GenreRow> Genres { get; set; } = new();
}

public class GenreSongRow
{
    public string Title { get; set; } = "";
    public string Isrc { get; set; } = "";
    public string Country { get; set; } = "";
    public string Artists { get; set; } = "";
}

public class GenreDetails
{
    public string Gid { get; set; } = "";
    public string Name { get; set; } = "";
    public long SongCount { get; set; }
    public List<GenreSongRow> Songs { get; set; } = new();
}
