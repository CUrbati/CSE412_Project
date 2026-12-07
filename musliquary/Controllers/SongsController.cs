using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using musliquary.Data;
using musliquary.Models;

namespace musliquary.Controllers;

[Authorize]
public class SongsController : Controller
{
    private readonly Db _db;

    public SongsController(Db db)
    {
        _db = db;
    }

    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // List songs with their artists, optionally filtered by the search text
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        if (page < 1)
        {
            page = 1;
        }
        var model = new SongsViewModel { Query = q?.Trim() ?? "", Page = page };
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();

        await using (var cmd = new NpgsqlCommand(
            "SELECT s.rid, COALESCE(s.name, '(untitled)'), COALESCE(s.isrc, '(no ISRC)'), COALESCE(s.country, ''), " +
            "COALESCE(string_agg(m.name, ', ' ORDER BY m.name), ''), " +
            "EXISTS (SELECT 1 FROM liked_song l WHERE l.uid = @uid AND l.rid = s.rid) " +
            "FROM song s " +
            "LEFT JOIN made_by mb ON mb.rid = s.rid " +
            "LEFT JOIN music_maker m ON m.mid = mb.maker_mid " +
            "WHERE @q = '' OR s.name ILIKE '%' || @q || '%' OR s.isrc ILIKE '%' || @q || '%' " +
            "OR EXISTS (SELECT 1 FROM made_by mb2 JOIN music_maker m2 ON m2.mid = mb2.maker_mid " +
            "           WHERE mb2.rid = s.rid AND m2.name ILIKE '%' || @q || '%') " +
            "GROUP BY s.rid, s.name, s.isrc, s.country ORDER BY s.name NULLS LAST, s.isrc NULLS LAST, s.rid LIMIT @size OFFSET @offset", conn))
        {
            cmd.Parameters.AddWithValue("uid", UserId);
            cmd.Parameters.AddWithValue("q", model.Query);
            cmd.Parameters.AddWithValue("size", model.PageSize);
            cmd.Parameters.AddWithValue("offset", (page - 1) * model.PageSize);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                model.Songs.Add(new SongRow
                {
                    Rid = reader.GetString(0),
                    Title = reader.GetString(1),
                    Isrc = reader.GetString(2),
                    Country = reader.GetString(3),
                    Artists = reader.GetString(4),
                    Liked = reader.GetBoolean(5)
                });
            }
        }

        await using (var cmd = new NpgsqlCommand(
            "SELECT COUNT(*) FROM song s WHERE @q = '' OR s.name ILIKE '%' || @q || '%' OR s.isrc ILIKE '%' || @q || '%' " +
            "OR EXISTS (SELECT 1 FROM made_by mb2 JOIN music_maker m2 ON m2.mid = mb2.maker_mid " +
            "           WHERE mb2.rid = s.rid AND m2.name ILIKE '%' || @q || '%')", conn))
        {
            cmd.Parameters.AddWithValue("q", model.Query);
            model.TotalCount = (long)(await cmd.ExecuteScalarAsync())!;
        }

        await using (var cmd = new NpgsqlCommand(
            "SELECT playlist_id, name FROM playlist WHERE uid = @uid ORDER BY name", conn))
        {
            cmd.Parameters.AddWithValue("uid", UserId);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                model.Playlists.Add(new PlaylistOption { Id = reader.GetInt32(0), Name = reader.GetString(1) });
            }
        }
        return View(model);
    }

    // Add a song to the end of a playlist (transaction)
    [HttpPost]
    public async Task<IActionResult> AddToPlaylist(string rid, int playlistId, string? q, int page = 1)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using (var cmd = new NpgsqlCommand(
            "INSERT INTO playlist_song (playlist_id, rid, position) " +
            "SELECT @pid, @rid, COALESCE(MAX(position), 0) + 1 FROM playlist_song WHERE playlist_id = @pid " +
            "AND EXISTS (SELECT 1 FROM playlist WHERE playlist_id = @pid AND uid = @uid) " +
            "ON CONFLICT (playlist_id, rid) DO NOTHING", conn, tx))
        {
            cmd.Parameters.AddWithValue("pid", playlistId);
            cmd.Parameters.AddWithValue("rid", rid);
            cmd.Parameters.AddWithValue("uid", UserId);
            var added = await cmd.ExecuteNonQueryAsync();
            TempData["Message"] = added > 0 ? "Song added to the playlist." : "That song is already in the playlist.";
        }

        await tx.CommitAsync();
        return RedirectToAction(nameof(Index), new { q, page });
    }

    // Like a song
    [HttpPost]
    public async Task<IActionResult> Like(string rid, string? q, int page = 1)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "INSERT INTO liked_song (uid, rid) VALUES (@uid, @rid) ON CONFLICT (uid, rid) DO NOTHING", conn);
        cmd.Parameters.AddWithValue("uid", UserId);
        cmd.Parameters.AddWithValue("rid", rid);
        await cmd.ExecuteNonQueryAsync();
        return RedirectToAction(nameof(Index), new { q, page });
    }

    // Remove a like
    [HttpPost]
    public async Task<IActionResult> Unlike(string rid, string? q, int page = 1)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "DELETE FROM liked_song WHERE uid = @uid AND rid = @rid", conn);
        cmd.Parameters.AddWithValue("uid", UserId);
        cmd.Parameters.AddWithValue("rid", rid);
        await cmd.ExecuteNonQueryAsync();
        return RedirectToAction(nameof(Index), new { q, page });
    }
}
