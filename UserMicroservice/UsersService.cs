namespace UserMicroservice;

public class UsersService : IUsersService
{
    private readonly IUsersRepository _usersRepository;
    private readonly IPasswordHasher _passwordHasher;
    
    public UsersService(IUsersRepository usersRepository, IPasswordHasher passwordHasher)
    {
        _usersRepository = usersRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<Guid> RegisterUserAsync(string firstName, string email, string password)
    {
        var user = await _usersRepository.GetByEmailAsync(email);

        if (user != null)
        {
            return Guid.Empty;
        }
        
        var hashedPassword = _passwordHasher.Generate(password);
        
        return await _usersRepository.CreateAsync(firstName, email, hashedPassword);
    }

    public async Task<(bool, User?)> VerifyUserPasswordAsync(string email, string password)
    {
        var user = await _usersRepository.GetByEmailAsync(email);
        
        if (user == null)
        {
            return (false, null);
        }
        
        var result = _passwordHasher.Verify(password, user.PasswordHash);

        return (result, user);
    }

    public async Task<Role?> GetRoleByUserIdAsync(Guid userId)
    {
        return await _usersRepository.GetRoleByUserIdAsync(userId);
    }
    
    public async Task<User?> GetUserAsync(Guid id)
    {
        return await _usersRepository.GetAsync(id);
    }
}