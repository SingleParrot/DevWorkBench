using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Identity;
// Cookie with HttpOnly 
// .NET Backens sets token back to Login dircetly as Cookie 
// as HTTP only and Secure
// best option
// setting cookie in backend
namespace DevWorkBench
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController(UserService _userService,TokenService _tokenService,AuthRoleService _roleService) : ControllerBase
    {
        // POST Router Login 
        [HttpPost]
        [Route("login")]
        public async Task<ActionResult> Login ([FromBody] RequestUser requestUser)
        {
            bool isUserValid = await _userService.CompareUserCredentials(requestUser);
            if (!isUserValid)
            {
                return Unauthorized();
            }

            User? dbUser = await _userService.GetUserByName(requestUser.Username);
            if (dbUser is null)
            {   
               return Unauthorized(); 
            }

            // Implement Access Token
            var accessToken = _tokenService.GenerateAccessToken(dbUser);

            // Implement Refresh Token
            var refreshToken = _tokenService.GenerateRefreshToken();

            // Adds Token with TokenService
            await _tokenService.AddToken(new Jwt(refreshToken,"refresh",dbUser,dbUser.Id,false));

            // Set Cookie in Refresh Token & Access Token
            Response.Cookies.Append("access_token",accessToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true, // SSL 
                SameSite = SameSiteMode.Strict, // CSRF Protection = only sends if Request is from the same site
                Expires = DateTimeOffset.UtcNow.AddMinutes(15),
                Path="/"
            });

            Response.Cookies.Append("refresh_token",refreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true, // SSL 
                SameSite = SameSiteMode.Strict, // CSRF Protection   
                Expires = DateTimeOffset.UtcNow.AddDays(7),
                Path="/api/auth" // send cookie to that path = frontend & API same origin 
            });
            
            // Creates new entry into the table jwt
            Jwt jwt = new Jwt(refreshToken,"refresh",dbUser,dbUser.Id,false);
            await _tokenService.AddToken(jwt);       
            
            return Ok(accessToken); // Returns code 200 and access toekn to save in RAM
        }

        [HttpPost("signup")]
        public async Task<ActionResult> SignUp([FromBody] RegisterRequestUser request)
        {
            // 1. Prüfen, ob Username oder E-Mail bereits existiert
            var existingUserName = await _userService.GetUserByName(request.Username);
            var existingUserEmail = await _userService.GetUserByEmail(request.Email);
            if (existingUserEmail != null || existingUserName != null)
            {
                return Conflict(new { message = "Username or email already exists." });
            }

            // 2. Standard-Rolle (z. B. "User") aus der Datenbank laden
            var roles = await _roleService.GetAllRolesAsync();

            long? defaultRoleId = roles
                .FirstOrDefault(r => string.Equals(r.RoleName, "User", StringComparison.OrdinalIgnoreCase))
                ?.RoleId;

            if (defaultRoleId is null)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Default user role not configured." });
            }

            // 3. User anlegen und Passwort sicher hashen
            var passwordHasher = new PasswordHasher<User>();
            var newUser = new User
            {
                Username = request.Username,
                Email = request.Email,
                RoleId = defaultRoleId.Value,
                IsActive = false // Auf true setzen, falls keine E-Mail-Bestätigung/Freischaltung nötig ist
            };
            newUser.Password = passwordHasher.HashPassword(newUser, request.Password);

            // 4. User in der Datenbank speichern
            await _userService.CreateUser(newUser);

            return StatusCode(StatusCodes.Status201Created, new { message = "User registered successfully." });
        }
          

        // POST Router Logout 
        [HttpPost("logout")]
        public async Task<ActionResult> Logout()
        {
            // Einheitlicher Cookie-Name: "refresh_token"
            if (!Request.Cookies.TryGetValue("refresh_token", out var refreshToken) || string.IsNullOrEmpty(refreshToken))
            {
                return Ok(new { message = "Logged out successfully" });
            }

            var success = await _tokenService.SetTokenToRevoked(refreshToken); // token cant be used if logged out 

            var cookieDeleteOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = "/api/auth"
            };

            Response.Cookies.Delete("refresh_token", cookieDeleteOptions);
            Response.Cookies.Delete("access_token", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = "/"
            });

            if (!success)
            {
                return BadRequest(new { message = "Token can not be revoked" });
            }

            return Ok(new { message = "Logged out successfully" });
        }

        // POST Router Refresh Token
        [HttpPost]
        [Route("refresh")]
        public async Task<ActionResult> Refresh()
        {
            var refreshToken = _tokenService.GenerateRefreshToken();
            Response.Cookies.Append("refresh_token",refreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true, // SSL 
                SameSite = SameSiteMode.Strict, // CSRF Protection   
                Expires = DateTimeOffset.UtcNow.AddDays(7),
                Path="/api/auth" // send cookie to that path = frontend & API same origin 
            });

            // Implement Refresh Token logic
            return Ok();
        }
    }
}
