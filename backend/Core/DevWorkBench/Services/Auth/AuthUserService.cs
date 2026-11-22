using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DevWorkBench
{
    public class UserService(UserContext _userContext,RoleContext _roleContext, AuthRoleService _authRoleService) {
        private readonly PasswordHasher<string> _hasher = new();

        public async Task<List<User>> GetAllUsers()
        {
            return await _userContext.Users.ToListAsync();
        }

        public async Task<User?> GetUserByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            var user = await _userContext.Users
                .FirstOrDefaultAsync(u => u.Username == name);

            if (user is not null)
            {
                await SetRoleAsync(user);
            }

            return user;
        }

        public async Task<User?> GetUserByEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            var user = await _userContext.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user is not null)
            {
                await SetRoleAsync(user);
            }

            return user;
        }

        public async Task SetRoleAsync(User user)
        {
            ArgumentNullException.ThrowIfNull(user);
            var role = await _authRoleService.GetRoleAsync((int)user.RoleId);
            if (role is not null)
            {
                user.Role = role;
            }
        }

        public async Task<User> CreateUser(User user)
        {
            ArgumentNullException.ThrowIfNull(user);
            _userContext.Users.Add(user);
            await _userContext.SaveChangesAsync();
            ConsoleLogger.Info($"Created User: {user.Username}");
            return user;
        }

        public async Task<User> UpdateUser(User user)
        {
            ArgumentNullException.ThrowIfNull(user);

            var dbUser = await _userContext.Users
                .FirstOrDefaultAsync(u => u.Id == user.Id);

            if (dbUser is null)
            {
                var message = $"Error while fetching User from Update User: {user.Username}";
                ConsoleLogger.Error(message);
                throw new UserException(message);
            }

            dbUser.Username = user.Username;
            if (!string.IsNullOrWhiteSpace(user.Password))
            {
                dbUser.Password = _hasher.HashPassword(dbUser.Username, user.Password);
            }

            dbUser.Email = user.Email;
            dbUser.IsActive = user.IsActive;
            dbUser.RoleId = user.RoleId;

            await _userContext.SaveChangesAsync();
            ConsoleLogger.Info($"Updated User: {dbUser.Username}");
            return dbUser;
        }

        public async Task<User> CreateUserAsync(string username, string email, string password, bool isActive = false)
        {
            long userRoleId = await _roleContext.Roles
                .Where(r => r.RoleName == "user")
                .Select(r => (long?)r.RoleId)
                .FirstOrDefaultAsync() ?? 1L;

            var newUser = new User
            {
                Username = username,
                Email = email,
                Password = _hasher.HashPassword(username, password),
                IsActive = isActive,
                RoleId = userRoleId
            };

            _userContext.Users.Add(newUser);
            await _userContext.SaveChangesAsync();

            return newUser;
        }

        public async Task<User?> DeleteUser(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            var user = await _userContext.Users
                .FirstOrDefaultAsync(u => u.Username == name);

            if (user is null)
            {
                return null;
            }

            _userContext.Users.Remove(user);
            await _userContext.SaveChangesAsync();

            ConsoleLogger.Info($"Deleted User: {user.Username}");
            return user;
        }

        public async Task<bool> CompareUserCredentials(RequestUser user)
        {
            if (string.IsNullOrWhiteSpace(user.Username) || string.IsNullOrWhiteSpace(user.Password))
            {
                return false;
            }

            var dbUser = await _userContext.Users
                .FirstOrDefaultAsync(u => u.Username == user.Username);

            if (dbUser is null || !dbUser.IsActive)
            {
                return false;
            }

            var result = _hasher.VerifyHashedPassword(dbUser.Username, dbUser.Password, user.Password);
            return result != PasswordVerificationResult.Failed;
        }
    }
}