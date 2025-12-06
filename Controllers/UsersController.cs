using EclQrCodeManagerAPI.Entities;
using EclQrCodeManagerAPI.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using EclQrCodeManagerAPI.Data;
using MimeKit;
using MailKit.Net.Smtp;
using System.Security.Cryptography;

namespace EclQrCodeManagerAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [EnableCors("AllowAll")]

    public class UsersController : ControllerBase
    {
        private readonly IUserService _service;
        private readonly ILogger<UsersController> _logger;
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public UsersController(IUserService service, ILogger<UsersController> logger, AppDbContext db, IConfiguration config)
        { _service = service; _logger = logger; _db = db; _config = config; }

        // Existing CRUD endpoints (consider protecting these with authorization)
        [HttpGet]
        //[Authorize]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

        // Option A: read tenantId from query string: GET /api/users?tenantId=abc
        [HttpGet("Email")]
        public async Task<IActionResult> GetEmail([FromQuery] string? Email = null)
        {
            try
            {
                // tenantId is a string variable (nullable) — NOT a method group
                var users = await _service.GetAllAsync(Email);
                _logger.LogInformation("GetAllByTenant returned {Count} users (email={Email})",
                    (users?.Count() ?? 0), Email);
                return Ok(users ?? new List<User>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving users (email={Email})", Email);
                return StatusCode(500, new { message = "An error occurred while retrieving users." });
            }
        }

        [HttpGet("{id}")]
        //[Authorize]
        [AllowAnonymous]
        public async Task<IActionResult> Get(int id)
        {
            var u = await _service.GetByIdAsync(id);
            if (u == null) return NotFound();
            return Ok(u);
        }

        [HttpPost]
        //[Authorize]
        [AllowAnonymous]
        public async Task<IActionResult> Create([FromBody] User user)
        {
            var created = await _service.CreateAsync(user);
            return CreatedAtAction(nameof(Get), new { id = created.UserID }, created);
        }

        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> Update(int id, [FromBody] User user)
        {
            if (id != user.UserID) return BadRequest();
            await _service.UpdateAsync(user);
            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }

        // New secure registration and login endpoints

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            try
            {
                // Basic validation
                if (string.IsNullOrWhiteSpace(request.Email))
                    return BadRequest(new { message = "Email is required." });

                var email = request.Email.Trim().ToLowerInvariant();

                if (!IsValidEmail(email))
                    return BadRequest(new { message = "Invalid email format." });

                if (!IsValidPassword(request.Password))
                    return BadRequest(new { message = "Password must be at least 8 characters and include uppercase, lowercase, number and special character." });

                if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Division) || string.IsNullOrWhiteSpace(request.BusinessUnit))
                    return BadRequest(new { message = "Name, division and business unit are required." });

                // Check uniqueness in Cosmos DB — use partition key (email)
                var existing = await _db.Users.WithPartitionKey(email).FirstOrDefaultAsync(u => u.Email == email);
                if (existing != null)
                    return Conflict(new { message = "Email already registered." });

                // Hash password
                //var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 12);
                var passwordHash = request.Password;

                // Create user record
                // var verificationToken = GenerateSecureToken();
                var verificationToken = "";
                var tokenExpiry = DateTime.UtcNow.AddHours(1);

                var user = new User
                {
                    Id = Guid.NewGuid().ToString(),
                    Email = email,
                    PasswordHash = passwordHash,
                    Username = request.Name,
                    Division = request.Division,
                    BusinessUnit = request.BusinessUnit,
                    Status = false, // emailVerified false
                    CreatedDate = DateTime.UtcNow,
                    VerificationToken = verificationToken,
                    VerificationTokenExpiry = tokenExpiry,
                    PartitionKey = email
                };

                await _db.Users.AddAsync(user);
                await _db.SaveChangesAsync();

                return Ok(new { message = "Registration successful. Please check your email to verify your account." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration");
                return StatusCode(500, new { message = "An error occurred during registration." });
            }
        }

        [HttpGet("verify")]
        [AllowAnonymous]
        public async Task<IActionResult> Verify([FromQuery] string token)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(token))
                    return BadRequest(new { message = "Invalid verification token." });

                var user = await _db.Users.FirstOrDefaultAsync(u => u.VerificationToken == token);
                if (user == null)
                    return BadRequest(new { message = "Invalid verification token." });

                if (!user.VerificationTokenExpiry.HasValue || user.VerificationTokenExpiry.Value < DateTime.UtcNow)
                    return BadRequest(new { message = "Verification token has expired." });

                user.Status = true; // mark emailVerified
                user.VerificationToken = null;
                user.VerificationTokenExpiry = null;

                // ensure partition key
                user.PartitionKey = user.Email?.ToLowerInvariant();

                _db.Users.Update(user);
                await _db.SaveChangesAsync();

                return Ok(new { message = "Email verified successfully. You can now log in." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying email");
                return StatusCode(500, new { message = "An error occurred while verifying email." });
            }
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var (success, message, token, user) = await _service.LoginAsync(request.Email, request.Password);
            if (!success)
                return BadRequest(new { message });

            // Set HttpOnly cookie
            Response.Cookies.Append("authToken", token, new Microsoft.AspNetCore.Http.CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddHours(1)
            });

            return Ok(new
            {
                message,
                user = new
                {
                    user.UserID,
                    user.Email,
                    user.Username,
                    user.Division,
                    user.BusinessUnit,
                    user.LastLoginDate
                }
            });
        }

        // New required endpoint: accept JSON body with email/password and verify credentials.
        // Use POST so clients can send JSON body (GET cannot have a body in browsers).
        [HttpPost("Loginverify")]
        [AllowAnonymous]
        public async Task<IActionResult> LoginVerify([FromBody] LoginRequest request)
        {
            try
            {
                if (request == null || string.IsNullOrWhiteSpace(request.Email))
                    return BadRequest(new { message = "Email is required." });

                var email = request.Email.Trim().ToLowerInvariant();

                // Query Cosmos DB in the partition for this email to keep provider translation simple
                var user = await _db.Users.WithPartitionKey(email)
                                         .FirstOrDefaultAsync(u => u.Email == email);

                if (user == null)
                {
                    return NotFound(new { message = "Invalid email" });
                }

                // Ensure password exists
                if (user.PasswordHash == null)
                {
                    _logger.LogWarning("User {Email} has no stored password.", email);
                    return Unauthorized(new { message = "Invalid password" });
                }

                    // Validate password by direct comparison with the stored value (no BCrypt).
                var passwordMatches = string.Equals(request.Password ?? string.Empty, user.PasswordHash ?? string.Empty, StringComparison.Ordinal);

                if (!passwordMatches)
                {
                    return Unauthorized(new { message = "Invalid password" });
                }

                // Success — return JSON for Angular to handle redirect
                return Ok(new { message = "Login successful", redirectUrl = "/dashboard" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in LoginVerify");
                return StatusCode(500, new { message = "An error occurred while verifying credentials." });
            }
        }

        [HttpPost("request-reset")]
        [AllowAnonymous]
        public async Task<IActionResult> RequestPasswordReset([FromBody] ResetRequest request)
        {
            var (success, message) = await _service.RequestPasswordResetAsync(request.Email);
            // Always return success message for security
            return Ok(new { message });
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            var (success, message) = await _service.ResetPasswordAsync(request.Token, request.NewPassword);
            if (!success)
                return BadRequest(new { message });

            return Ok(new { message });
        }

        // Helper methods used by controller registration flow
        private bool IsValidEmail(string email)
        {
            var emailRegex = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return Regex.IsMatch(email, emailRegex);
        }

        private bool IsValidPassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8) return false;
            return Regex.IsMatch(password, @"[A-Z]") && Regex.IsMatch(password, @"[a-z]") &&
                   Regex.IsMatch(password, @"[0-9]") && Regex.IsMatch(password, @"[^A-Za-z0-9]");
        }

        private string GenerateSecureToken(int size = 32)
        {
            var bytes = new byte[size];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        private async Task SendVerificationEmail(string email, string token)
        {
            var emailSettings = _config.GetSection("Email");
            var smtpServer = emailSettings["SmtpServer"];
            var port = _config.GetValue<int>("Email:Port", 587);
            var username = emailSettings["Username"];
            var password = emailSettings["Password"];
            var fromEmail = emailSettings["FromEmail"];
            var fromName = emailSettings["FromName"];
            var frontendBaseUrl = emailSettings["FrontendBaseUrl"] ?? "https://yourapp.com";

            var verifyUrl = $"{frontendBaseUrl.TrimEnd('/')}/verify?token={Uri.EscapeDataString(token)}";

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromName, fromEmail));
            message.To.Add(new MailboxAddress("", email));
            message.Subject = "Verify Your Email - EclQrCodeManager";

            var bodyBuilder = new BodyBuilder();
            bodyBuilder.HtmlBody = $@"
                <h2>Welcome to EclQrCodeManager!</h2>
                <p>Please click the link below to verify your email address:</p>
                <p><a href='{verifyUrl}'>Verify Email</a></p>
                <p>This link will expire in 1 hour.</p>
            ";
            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(smtpServer, port, MailKit.Security.SecureSocketOptions.StartTls);
            if (!string.IsNullOrEmpty(username) || !string.IsNullOrEmpty(password))
            {
                await client.AuthenticateAsync(username, password);
            }
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }

    // Request models
    public class RegisterRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Division { get; set; } = string.Empty;
        public string BusinessUnit { get; set; } = string.Empty;
    }

    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class ResetRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordRequest
    {
        public string Token { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }
}
