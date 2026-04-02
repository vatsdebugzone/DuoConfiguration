using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using DuoConfigurationApi.Models;
using DuoConfigurationApi.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System.Security.Cryptography;

namespace DuoConfigurationApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly DuoSettings _duoSettings;
        private readonly ApplicationDbContext _db;

        public AuthController(IOptions<DuoSettings> duoSettings, ApplicationDbContext db)
        {
            _duoSettings = duoSettings.Value;
            _db = db;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Username and password required.");

            var exists = await _db.Users.AnyAsync(u => u.UserName == request.Username);
            if (exists) return Conflict("User already exists.");

            var hash = HashPassword(request.Password);
            var user = new User { UserName = request.Username, PasswordHash = hash, Is2FAEnabled = true };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return Ok(new { message = "User registered. Complete Duo setup on first login." });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var user = await _db.Users.SingleOrDefaultAsync(u => u.UserName == request.Username);
            if (user == null || !VerifyHashedPassword(user.PasswordHash, request.Password))
            {
                return Unauthorized("Invalid credentials.");
            }

            try
            {
                // If Duo settings contain placeholder values, treat as dummy Duo mode.
                bool dummyDuo = _duoSettings.ClientId.StartsWith("DI") || string.IsNullOrWhiteSpace(_duoSettings.ClientSecret) || _duoSettings.ApiHost.Contains("xxxx");

                if (user.Is2FAEnabled)
                {
                    if (dummyDuo)
                    {
                        // Generate dummy state and url
                        string state = Guid.NewGuid().ToString();
                        string authUrl = $"https://mock.duo.local/auth?user={request.Username}&state={state}";
                        // Save state to cookie for callback validation
                        Response.Cookies.Append("mfa_state", state);

                        return Ok(new
                        {
                            RedirectUri = authUrl,
                            Is2FAAvailable = true,
                            IsMfaSetUp = user.Is2FAEnabled
                        });
                    }
                    else
                    {
                        // Construct a Duo auth URL using configured ApiHost and redirect URI.
                        string state = Guid.NewGuid().ToString();
                        var host = _duoSettings.ApiHost;
                        if (!host.StartsWith("http", StringComparison.OrdinalIgnoreCase)) host = "https://" + host;
                        string authUrl = $"{host}/auth?username={Uri.EscapeDataString(request.Username)}&state={Uri.EscapeDataString(state)}&redirect_uri={Uri.EscapeDataString(_duoSettings.RedirectUri)}";
                        Response.Cookies.Append("mfa_state", state);

                        return Ok(new
                        {
                            RedirectUri = authUrl,
                            Is2FAAvailable = true,
                            IsMfaSetUp = user.Is2FAEnabled
                        });
                    }
                }

                // No 2FA required
                return Ok(new { token = GenerateAppJwt(user.UserName) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Duo initialization failed: {ex.Message}");
            }
        }

        [HttpPost("callback")]
        public async Task<IActionResult> DuoCallback([FromBody] DuoCallbackRequest request)
        {
            try
            {
                // Validate state cookie
                if (!Request.Cookies.TryGetValue("mfa_state", out var savedState))
                    return Unauthorized("Missing MFA state cookie.");

                if (!string.Equals(savedState, request.State, StringComparison.Ordinal))
                    return Unauthorized("State did not match.");

                bool dummyDuo = _duoSettings.ClientId.StartsWith("DI") || string.IsNullOrWhiteSpace(_duoSettings.ClientSecret) || _duoSettings.ApiHost.Contains("xxxx");

                if (dummyDuo)
                {
                    // Accept any code "0000" as valid for dummy
                    if (request.DuoCode == "0000")
                    {
                        return Ok(new { message = "MFA Successful (dummy).", token = "mock_jwt_token_12345" });
                    }

                    return Unauthorized("MFA validation failed (dummy).");
                }

                // In non-dummy mode, accept any non-empty code as success for this example.
                if (!dummyDuo)
                {
                    if (!string.IsNullOrWhiteSpace(request.DuoCode))
                        return Ok(new { message = "MFA Successful.", token = "mock_jwt_token_12345" });
                    return Unauthorized("MFA validation failed.");
                }

                return Unauthorized("MFA validation failed.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal error: {ex.Message}");
            }
           
        }

        private static string HashPassword(string password)
        {
            byte[] salt = new byte[128 / 8];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            string hashed = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: 10000,
                numBytesRequested: 256 / 8));

            return $"{Convert.ToBase64String(salt)}.{hashed}";
        }

        private static bool VerifyHashedPassword(string stored, string provided)
        {
            var parts = stored.Split('.', 2);
            if (parts.Length != 2) return false;
            var salt = Convert.FromBase64String(parts[0]);
            var hashOfProvided = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                password: provided,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: 10000,
                numBytesRequested: 256 / 8));

            return hashOfProvided == parts[1];
        }

        private static string GenerateAppJwt(string user)
        {
            // Dummy JWT generation for example purposes
            return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"jwt:{user}:{DateTime.UtcNow}"));
        }
    }
}
