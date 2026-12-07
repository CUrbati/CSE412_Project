using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using musliquary.Data;
using musliquary.Models;

namespace musliquary.Controllers;

[Authorize]
public class AnalyticsController : Controller
{
    private readonly Db _db;

    public AnalyticsController(Db db)
    {
        _db = db;
    }

    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // Counts, top artists and the saved analytics row for the logged in user
    public async Task<IActionResult> Index()
    {
        var model = new AnalyticsViewModel();
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();

        await using (var cmd = new NpgsqlCommand(
            "SELECT (SELECT COUNT(*) FROM playlist WHERE uid = @uid), " +
            "(SELECT COUNT(*) FROM playlist_song ps JOIN playlist p ON p.playlist_id = ps.playlist_id WHERE p.uid = @uid), " +
            "(SELECT COUNT(*) FROM liked_song WHERE uid = @uid)", conn))
        {
            cmd.Parameters.AddWithValue("uid", UserId);
            await using var reader = await cmd.ExecuteReaderAsync();
            await reader.ReadAsync();
            model.Playlists = reader.GetInt64(0);
            model.PlaylistSongs = reader.GetInt64(1);
            model.LikedSongs = reader.GetInt64(2);
        }

        await using (var cmd = new NpgsqlCommand(
            "SELECT m.name, COUNT(*) AS likes " +
            "FROM liked_song l " +
            "JOIN made_by mb ON mb.rid = l.rid " +
            "JOIN music_maker m ON m.mid = mb.maker_mid " +
            "WHERE l.uid = @uid GROUP BY m.name ORDER BY likes DESC, m.name LIMIT 5", conn))
        {
            cmd.Parameters.AddWithValue("uid", UserId);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                model.TopArtists.Add(new ArtistLikeCount { Name = reader.GetString(0), Likes = reader.GetInt64(1) });
            }
        }

        await using (var cmd = new NpgsqlCommand(
            "SELECT COALESCE(g.name, a.top_genre_gid), a.top_location, a.updated_at " +
            "FROM analytics a LEFT JOIN genre g ON g.gid = a.top_genre_gid WHERE a.uid = @uid", conn))
        {
            cmd.Parameters.AddWithValue("uid", UserId);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                model.TopGenre = reader.IsDBNull(0) ? null : reader.GetString(0);
                model.TopLocation = reader.IsDBNull(1) ? null : reader.GetString(1);
                model.UpdatedAt = reader.GetDateTime(2);
            }
        }
        return View(model);
    }

    // Work out the top genre and country from the liked songs and save them
    [HttpPost]
    public async Task<IActionResult> Refresh()
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "INSERT INTO analytics (uid, top_genre_gid, top_location) VALUES (@uid, " +
            "(SELECT s.gid FROM liked_song l JOIN song s ON s.rid = l.rid WHERE l.uid = @uid " +
            " GROUP BY s.gid ORDER BY COUNT(*) DESC, s.gid LIMIT 1), " +
            "(SELECT s.country FROM liked_song l JOIN song s ON s.rid = l.rid WHERE l.uid = @uid AND s.country IS NOT NULL " +
            " GROUP BY s.country ORDER BY COUNT(*) DESC, s.country LIMIT 1)) " +
            "ON CONFLICT (uid) DO UPDATE SET top_genre_gid = EXCLUDED.top_genre_gid, " +
            "top_location = EXCLUDED.top_location, updated_at = CURRENT_TIMESTAMP", conn);
        cmd.Parameters.AddWithValue("uid", UserId);
        await cmd.ExecuteNonQueryAsync();
        return RedirectToAction(nameof(Index));
    }
}
