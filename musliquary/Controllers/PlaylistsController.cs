using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using musliquary.Data;
using musliquary.Models;

namespace musliquary.Controllers;

[Authorize]
public class PlaylistsController : Controller
{
    private readonly Db _db;

    public PlaylistsController(Db db)
    {
        _db = db;
    }

    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // Show the user's playlists using the v_playlist_summary view
    public async Task<IActionResult> Index()
    {
        var list = new List<PlaylistSummary>();
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT playlist_id, name, description, song_count, created_at " +
            "FROM v_playlist_summary WHERE uid = @uid ORDER BY created_at DESC", conn);
        cmd.Parameters.AddWithValue("uid", UserId);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new PlaylistSummary
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Description = reader.IsDBNull(2) ? null : reader.GetString(2),
                SongCount = reader.GetInt64(3),
                CreatedAt = reader.GetDateTime(4)
            });
        }
        return View(list);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new PlaylistForm());
    }

    // Insert a new playlist
    [HttpPost]
    public async Task<IActionResult> Create(PlaylistForm model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await using var conn = _db.CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO playlist (uid, name, description) VALUES (@uid, @name, @description)", conn);
            cmd.Parameters.AddWithValue("uid", UserId);
            cmd.Parameters.AddWithValue("name", model.Name.Trim());
            cmd.Parameters.AddWithValue("description", (object?)model.Description ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError(nameof(model.Name), "You already have a playlist with this name.");
            return View(model);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT name, description FROM playlist WHERE playlist_id = @id AND uid = @uid", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("uid", UserId);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return NotFound();
        }
        return View(new PlaylistForm
        {
            Id = id,
            Name = reader.GetString(0),
            Description = reader.IsDBNull(1) ? null : reader.GetString(1)
        });
    }

    // Update the name and description
    [HttpPost]
    public async Task<IActionResult> Edit(PlaylistForm model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await using var conn = _db.CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "UPDATE playlist SET name = @name, description = @description " +
                "WHERE playlist_id = @id AND uid = @uid", conn);
            cmd.Parameters.AddWithValue("name", model.Name.Trim());
            cmd.Parameters.AddWithValue("description", (object?)model.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("id", model.Id);
            cmd.Parameters.AddWithValue("uid", UserId);
            var rows = await cmd.ExecuteNonQueryAsync();
            if (rows == 0)
            {
                return NotFound();
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError(nameof(model.Name), "You already have a playlist with this name.");
            return View(model);
        }
        return RedirectToAction(nameof(Index));
    }

    // Delete a playlist (its songs are removed by ON DELETE CASCADE)
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "DELETE FROM playlist WHERE playlist_id = @id AND uid = @uid", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("uid", UserId);
        await cmd.ExecuteNonQueryAsync();
        return RedirectToAction(nameof(Index));
    }

    // Show one playlist with its songs and artists (joins)
    public async Task<IActionResult> Details(int id)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();

        PlaylistDetails details;
        await using (var cmd = new NpgsqlCommand(
            "SELECT name, description FROM playlist WHERE playlist_id = @id AND uid = @uid", conn))
        {
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("uid", UserId);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return NotFound();
            }
            details = new PlaylistDetails
            {
                Id = id,
                Name = reader.GetString(0),
                Description = reader.IsDBNull(1) ? null : reader.GetString(1)
            };
        }

        await using (var cmd = new NpgsqlCommand(
            "SELECT ps.rid, ps.position, COALESCE(s.name, '(untitled)'), COALESCE(s.isrc, '(no ISRC)'), " +
            "COALESCE(string_agg(m.name, ', ' ORDER BY m.name), '') " +
            "FROM playlist_song ps " +
            "JOIN song s ON s.rid = ps.rid " +
            "LEFT JOIN made_by mb ON mb.rid = s.rid " +
            "LEFT JOIN music_maker m ON m.mid = mb.maker_mid " +
            "WHERE ps.playlist_id = @id " +
            "GROUP BY ps.rid, ps.position, s.name, s.isrc ORDER BY ps.position", conn))
        {
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                details.Songs.Add(new PlaylistSongRow
                {
                    Rid = reader.GetString(0),
                    Position = reader.GetInt32(1),
                    Title = reader.GetString(2),
                    Isrc = reader.GetString(3),
                    Artists = reader.GetString(4)
                });
            }
        }
        return View(details);
    }

    // Remove a song, then renumber the positions in one transaction
    [HttpPost]
    public async Task<IActionResult> RemoveSong(int id, string rid)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using (var cmd = new NpgsqlCommand(
            "DELETE FROM playlist_song WHERE playlist_id = @id AND rid = @rid " +
            "AND EXISTS (SELECT 1 FROM playlist WHERE playlist_id = @id AND uid = @uid)", conn, tx))
        {
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("rid", rid);
            cmd.Parameters.AddWithValue("uid", UserId);
            await cmd.ExecuteNonQueryAsync();
        }

        await using (var cmd = new NpgsqlCommand(
            "UPDATE playlist_song ps SET position = r.n " +
            "FROM (SELECT rid, ROW_NUMBER() OVER (ORDER BY position) AS n " +
            "      FROM playlist_song WHERE playlist_id = @id) r " +
            "WHERE ps.playlist_id = @id AND ps.rid = r.rid", conn, tx))
        {
            cmd.Parameters.AddWithValue("id", id);
            await cmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        return RedirectToAction(nameof(Details), new { id });
    }
}
