using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using musliquary.Data;
using musliquary.Models;

namespace musliquary.Controllers;

public class HomeController : Controller
{
    private readonly Db _db;

    public HomeController(Db db)
    {
        _db = db;
    }

    // Home page with a few counts from the database
    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel();
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new Npgsql.NpgsqlCommand(
            "SELECT (SELECT COUNT(*) FROM song), (SELECT COUNT(*) FROM music_maker), (SELECT COUNT(*) FROM genre)", conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        model.Songs = reader.GetInt64(0);
        model.Makers = reader.GetInt64(1);
        model.Genres = reader.GetInt64(2);
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
