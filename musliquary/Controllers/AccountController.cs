using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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
}
