namespace UserMicroservice;

public interface IUsersRepository
{
    Task<Guid> CreateAsync(string name, string email, string passwordHashed);
    Task<User?> GetAsync(Guid id);
    Task<User?> GetByEmailAsync(string email);
    Task<Role?> GetRoleByUserIdAsync(Guid userId);
}