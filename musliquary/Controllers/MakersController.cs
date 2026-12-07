using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using NpgsqlTypes;
using musliquary.Data;
using musliquary.Models;

namespace musliquary.Controllers;

[Authorize]
public class MakersController : Controller
{
    private readonly Db _db;

    public MakersController(Db db)
    {
        _db = db;
    }

    // List artists and bands, optionally filtered by name
    public async Task<IActionResult> Index(string? q)
    {
        var model = new MakersViewModel { Query = q?.Trim() ?? "" };
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT m.mid, m.name, m.country, " +
            "CASE WHEN a.mid IS NOT NULL THEN 'Artist' WHEN b.mid IS NOT NULL THEN 'Band' ELSE 'Other' END, " +
            "(SELECT COUNT(*) FROM made_by mb WHERE mb.maker_mid = m.mid) " +
            "FROM music_maker m " +
            "LEFT JOIN artist a ON a.mid = m.mid " +
            "LEFT JOIN band b ON b.mid = m.mid " +
            "WHERE @q = '' OR m.name ILIKE '%' || @q || '%' " +
            "ORDER BY m.name LIMIT 100", conn);
        cmd.Parameters.AddWithValue("q", model.Query);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            model.Makers.Add(new MakerRow
            {
                Mid = reader.GetString(0),
                Name = reader.GetString(1),
                Country = reader.IsDBNull(2) ? "" : reader.GetString(2),
                Type = reader.GetString(3),
                SongCount = reader.GetInt64(4)
            });
        }
        return View(model);
    }

    // Show one artist or band with related members or bands, and their songs
    public async Task<IActionResult> Details(string id)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();

        var details = await LoadMaker(conn, id);
        if (details == null)
        {
            return NotFound();
        }

        var relatedSql = details.Type == "Band"
            ? "SELECT m.mid, m.name FROM part_of po JOIN music_maker m ON m.mid = po.artist_mid WHERE po.band_mid = @id ORDER BY m.name"
            : "SELECT m.mid, m.name FROM part_of po JOIN music_maker m ON m.mid = po.band_mid WHERE po.artist_mid = @id ORDER BY m.name";
        await using (var cmd = new NpgsqlCommand(relatedSql, conn))
        {
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                details.Related.Add(new RelatedMaker { Mid = reader.GetString(0), Name = reader.GetString(1) });
            }
        }

        await using (var cmd = new NpgsqlCommand(
            "SELECT s.rid, COALESCE(s.name, '(untitled)'), COALESCE(s.isrc, '(no ISRC)'), COALESCE(s.country, '') " +
            "FROM made_by mb JOIN song s ON s.rid = mb.rid " +
            "WHERE mb.maker_mid = @id ORDER BY s.name NULLS LAST, s.isrc NULLS LAST LIMIT 100", conn))
        {
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                details.Songs.Add(new MakerSong
                {
                    Rid = reader.GetString(0),
                    Title = reader.GetString(1),
                    Isrc = reader.GetString(2),
                    Country = reader.GetString(3)
                });
            }
        }
        return View(details);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new MakerForm());
    }

    // Insert into music_maker and then artist or band, in one transaction
    [HttpPost]
    public async Task<IActionResult> Create(MakerForm model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var mid = Guid.NewGuid().ToString();
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using (var cmd = new NpgsqlCommand(
            "INSERT INTO music_maker (mid, name, country) VALUES (@mid, @name, @country)", conn, tx))
        {
            cmd.Parameters.AddWithValue("mid", mid);
            cmd.Parameters.AddWithValue("name", model.Name.Trim());
            cmd.Parameters.Add(new NpgsqlParameter("country", NpgsqlDbType.Varchar) { Value = string.IsNullOrWhiteSpace(model.Country) ? DBNull.Value : model.Country.Trim() });
            await cmd.ExecuteNonQueryAsync();
        }

        if (model.Type == "Band")
        {
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO band (mid, formed_date) VALUES (@mid, @date)", conn, tx);
            cmd.Parameters.AddWithValue("mid", mid);
            cmd.Parameters.Add(new NpgsqlParameter("date", NpgsqlDbType.Date) { Value = (object?)model.Date ?? DBNull.Value });
            await cmd.ExecuteNonQueryAsync();
        }
        else
        {
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO artist (mid, gender, birth_date) VALUES (@mid, @gender, @date)", conn, tx);
            cmd.Parameters.AddWithValue("mid", mid);
            cmd.Parameters.Add(new NpgsqlParameter("gender", NpgsqlDbType.Varchar) { Value = (object?)model.Gender ?? DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("date", NpgsqlDbType.Date) { Value = (object?)model.Date ?? DBNull.Value });
            await cmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        return RedirectToAction(nameof(Details), new { id = mid });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        var details = await LoadMaker(conn, id);
        if (details == null)
        {
            return NotFound();
        }
        return View(new MakerForm
        {
            Mid = details.Mid,
            Name = details.Name,
            Country = details.Country,
            Type = details.Type,
            Gender = details.Gender,
            Date = details.Date
        });
    }

    // Update music_maker and then artist or band, in one transaction
    [HttpPost]
    public async Task<IActionResult> Edit(MakerForm model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using (var cmd = new NpgsqlCommand(
            "UPDATE music_maker SET name = @name, country = @country WHERE mid = @mid", conn, tx))
        {
            cmd.Parameters.AddWithValue("name", model.Name.Trim());
            cmd.Parameters.Add(new NpgsqlParameter("country", NpgsqlDbType.Varchar) { Value = string.IsNullOrWhiteSpace(model.Country) ? DBNull.Value : model.Country.Trim() });
            cmd.Parameters.AddWithValue("mid", model.Mid);
            var rows = await cmd.ExecuteNonQueryAsync();
            if (rows == 0)
            {
                return NotFound();
            }
        }

        if (model.Type == "Band")
        {
            await using var cmd = new NpgsqlCommand(
                "UPDATE band SET formed_date = @date WHERE mid = @mid", conn, tx);
            cmd.Parameters.Add(new NpgsqlParameter("date", NpgsqlDbType.Date) { Value = (object?)model.Date ?? DBNull.Value });
            cmd.Parameters.AddWithValue("mid", model.Mid);
            await cmd.ExecuteNonQueryAsync();
        }
        else
        {
            await using var cmd = new NpgsqlCommand(
                "UPDATE artist SET gender = @gender, birth_date = @date WHERE mid = @mid", conn, tx);
            cmd.Parameters.Add(new NpgsqlParameter("gender", NpgsqlDbType.Varchar) { Value = (object?)model.Gender ?? DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("date", NpgsqlDbType.Date) { Value = (object?)model.Date ?? DBNull.Value });
            cmd.Parameters.AddWithValue("mid", model.Mid);
            await cmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        return RedirectToAction(nameof(Details), new { id = model.Mid });
    }

    // Delete the maker (artist, band and made_by rows go with it by ON DELETE CASCADE)
    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("DELETE FROM music_maker WHERE mid = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
        return RedirectToAction(nameof(Index));
    }

    private static async Task<MakerDetails?> LoadMaker(NpgsqlConnection conn, string id)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT m.name, m.country, a.mid IS NOT NULL, b.mid IS NOT NULL, a.gender, a.birth_date, b.formed_date " +
            "FROM music_maker m " +
            "LEFT JOIN artist a ON a.mid = m.mid " +
            "LEFT JOIN band b ON b.mid = m.mid " +
            "WHERE m.mid = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        var isArtist = reader.GetBoolean(2);
        var isBand = reader.GetBoolean(3);
        var details = new MakerDetails
        {
            Mid = id,
            Name = reader.GetString(0),
            Country = reader.IsDBNull(1) ? "" : reader.GetString(1),
            Type = isBand ? "Band" : "Artist",
            Gender = reader.IsDBNull(4) ? null : reader.GetString(4)
        };
        if (isArtist && !reader.IsDBNull(5))
        {
            details.Date = reader.GetFieldValue<DateOnly>(5);
        }
        else if (isBand && !reader.IsDBNull(6))
        {
            details.Date = reader.GetFieldValue<DateOnly>(6);
        }
        return details;
    }
}
