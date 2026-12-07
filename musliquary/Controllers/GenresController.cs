using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using musliquary.Data;
using musliquary.Models;

namespace musliquary.Controllers;

[Authorize]
public class GenresController : Controller
{
    private readonly Db _db;

    public GenresController(Db db)
    {
        _db = db;
    }

    // List genres with how many songs each has (LEFT JOIN and GROUP BY)
    public async Task<IActionResult> Index(string? q)
    {
        var model = new GenresViewModel { Query = q?.Trim() ?? "" };
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT g.gid, COALESCE(g.name, g.gid), COUNT(s.rid) AS songs " +
            "FROM genre g LEFT JOIN song s ON s.gid = g.gid " +
            "WHERE @q = '' OR g.name ILIKE '%' || @q || '%' OR g.gid ILIKE '%' || @q || '%' " +
            "GROUP BY g.gid, g.name ORDER BY songs DESC, g.name LIMIT 200", conn);
        cmd.Parameters.AddWithValue("q", model.Query);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            model.Genres.Add(new GenreRow { Gid = reader.GetString(0), Name = reader.GetString(1), SongCount = reader.GetInt64(2) });
        }
        return View(model);
    }

    // Show the songs in one genre with their artists
    public async Task<IActionResult> Details(string id)
    {
        var details = new GenreDetails { Gid = id };
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();

        await using (var cmd = new NpgsqlCommand("SELECT COALESCE(name, gid) FROM genre WHERE gid = @id", conn))
        {
            cmd.Parameters.AddWithValue("id", id);
            details.Name = (await cmd.ExecuteScalarAsync()) as string ?? id;
        }

        await using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM song WHERE gid = @id", conn))
        {
            cmd.Parameters.AddWithValue("id", id);
            details.SongCount = (long)(await cmd.ExecuteScalarAsync())!;
        }

        await using (var cmd = new NpgsqlCommand(
            "SELECT COALESCE(s.name, '(untitled)'), COALESCE(s.isrc, '(no ISRC)'), COALESCE(s.country, ''), " +
            "COALESCE(string_agg(m.name, ', ' ORDER BY m.name), '') " +
            "FROM song s " +
            "LEFT JOIN made_by mb ON mb.rid = s.rid " +
            "LEFT JOIN music_maker m ON m.mid = mb.maker_mid " +
            "WHERE s.gid = @id " +
            "GROUP BY s.rid, s.name, s.isrc, s.country ORDER BY s.name NULLS LAST, s.isrc NULLS LAST LIMIT 100", conn))
        {
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                details.Songs.Add(new GenreSongRow
                {
                    Title = reader.GetString(0),
                    Isrc = reader.GetString(1),
                    Country = reader.GetString(2),
                    Artists = reader.GetString(3)
                });
            }
        }
        return View(details);
    }
}
