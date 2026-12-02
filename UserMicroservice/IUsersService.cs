namespace UserMicroservice;

public interface IUsersService
{
    Task<Guid> RegisterUserAsync(string firstName, string email, string password);
    Task<User?> GetUserAsync(Guid id);
    Task<(bool, User?)> VerifyUserPasswordAsync(string email, string password);
    Task<Role?> GetRoleByUserIdAsync(Guid userId);
}