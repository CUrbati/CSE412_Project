using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;
using musliquary.Data;
using musliquary.Models;

namespace musliquary.Controllers;

public class AccountController : Controller
{
    private readonly Db _db;
    private readonly PasswordHasher<string> _hasher = new();

    public AccountController(Db db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    // Save a new user with a hashed password
    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim().ToLowerInvariant();
        var hash = _hasher.HashPassword(email, model.Password);

        int uid;
        try
        {
            await using var conn = _db.CreateConnection();
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO users (email, password) VALUES (@email, @password) RETURNING uid", conn);
            cmd.Parameters.AddWithValue("email", email);
            cmd.Parameters.AddWithValue("password", hash);
            uid = (int)(await cmd.ExecuteScalarAsync())!;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        await SignInUser(uid, email);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View(new LoginViewModel());
    }

    // Look the user up by email and check the password
    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim().ToLowerInvariant();

        int uid = 0;
        string? storedHash = null;
        await using (var conn = _db.CreateConnection())
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "SELECT uid, password FROM users WHERE email = @email", conn);
            cmd.Parameters.AddWithValue("email", email);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                uid = reader.GetInt32(0);
                storedHash = reader.GetString(1);
            }
        }

        if (storedHash == null || !PasswordMatches(email, storedHash, model.Password))
        {
            ModelState.AddModelError("", "Invalid email or password.");
            return View(model);
        }

        await SignInUser(uid, email);
        return RedirectToAction("Index", "Home");
    }

    // Remove the login cookie
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // Old sample users have fake hashes, so a bad hash just means no match
    private bool PasswordMatches(string email, string storedHash, string password)
    {
        try
        {
            var result = _hasher.VerifyHashedPassword(email, storedHash, password);
            return result != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private async Task SignInUser(int uid, string email)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, uid.ToString()),
            new(ClaimTypes.Name, email)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }
    //retrive genres
    private async Task LoadGenres(NpgsqlConnection conn, ProfileViewModel model)
    {
        await using var cmd = new NpgsqlCommand("SELECT gid, COALESCE(name, gid) FROM genre ORDER BY COALESCE(name, gid)", conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            model.Genres.Add(new SelectListItem(reader.GetString(1), reader.GetString(0)));
        }
    }
    //display profile
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        int uid = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var model = new ProfileViewModel();
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using (var cmd = new NpgsqlCommand("SELECT first_name, last_name, favorite_genre_gid FROM users WHERE uid = @uid", conn))
        {
            cmd.Parameters.AddWithValue("uid", uid);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return NotFound();
            model.FirstName = reader.IsDBNull(0) ? null : reader.GetString(0);
            model.LastName = reader.IsDBNull(1) ? null : reader.GetString(1);
            model.FavoriteGenre = reader.IsDBNull(2) ? null : reader.GetString(2);
        }
        await LoadGenres(conn, model);
        return View(model);
    }
    //update profile
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        int uid = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await LoadGenres(conn, model);
        if (!string.IsNullOrEmpty(model.FavoriteGenre) && !model.Genres.Any(g => g.Value == model.FavoriteGenre))
        {
             ModelState.AddModelError("FavoriteGenre", "Select a valid genre.");
        }
        if (!ModelState.IsValid) return View(model);
        await using var cmd = new NpgsqlCommand("UPDATE users SET first_name = @first, last_name = @last, favorite_genre_gid = @genre WHERE uid = @uid", conn);
        cmd.Parameters.AddWithValue("uid", uid);
        cmd.Parameters.AddWithValue("first", NpgsqlTypes.NpgsqlDbType.Varchar, (object?)model.FirstName ?? DBNull.Value);
        cmd.Parameters.AddWithValue("last", NpgsqlTypes.NpgsqlDbType.Varchar, (object?)model.LastName ?? DBNull.Value);
        cmd.Parameters.AddWithValue("genre", NpgsqlTypes.NpgsqlDbType.Varchar, (object?)model.FavoriteGenre ?? DBNull.Value);
        if (await cmd.ExecuteNonQueryAsync() == 0) return NotFound();
        TempData["Success"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Profile));
    }
}
