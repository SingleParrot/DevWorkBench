using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevWorkBench
{
    [ApiController]
    [Route("api/admin/users")]
    [Authorize(Roles = "admin")]
    public class UserController(UserService _userService) : ControllerBase
    {
        // GET api/admin/users/{name}
        [HttpGet("{name}")]
        public async Task<ActionResult<User>> GetUserByName(string name)
        {
            var user = await _userService.GetUserByName(name);
            if (user is null)
            {
                return NotFound(new { message = $"User '{name}' not found." });
            }

            return Ok(user);
        }

        // GET api/admin/users
        [HttpGet]
        public async Task<ActionResult<List<User>>> GetAllUsers()
        {
            var users = await _userService.GetAllUsers();
            return Ok(users);
        }

        // POST api/admin/users
        [HttpPost]
        public async Task<ActionResult> AddUser([FromBody] RegisterRequestUser request)
        {
            var existingName = await _userService.GetUserByName(request.Username);
            var existingEmail = await _userService.GetUserByEmail(request.Email);
            if (existingName is not null || existingEmail is not null)
            {
                return Conflict(new { message = "Username or email already exists." });
            }

            var createdUser = await _userService.CreateUserAsync(
                request.Username,
                request.Email,
                request.Password,
                isActive: true // Admin legt User an -> direkt aktiv (oder nach Bedarf false)
            );

            return CreatedAtAction(nameof(GetUserByName), new { name = createdUser.Username }, createdUser);
        }

        // PUT api/admin/users/{name}
        [HttpPut("{name}")]
        public async Task<ActionResult> UpdateUser(string name, [FromBody] User user)
        {
            var existingUser = await _userService.GetUserByName(name);
            if (existingUser is null)
            {
                return NotFound(new { message = $"User '{name}' not found." });
            }

            existingUser.Email = user.Email;
            existingUser.IsActive = user.IsActive;
            existingUser.RoleId = user.RoleId;

            await _userService.UpdateUser(existingUser);
            return Ok(new { message = "User updated successfully." });
        }

        // DELETE api/admin/users/{name}
        [HttpDelete("{name}")]
        public async Task<ActionResult> DeleteUser(string name)
        {
            var deletedUser = await _userService.DeleteUser(name);
            if (deletedUser is null)
            {
                return NotFound(new { message = $"User '{name}' not found." });
            }

            return Ok(new { message = $"User '{name}' deleted." });
        }
    }
}