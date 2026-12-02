using Microsoft.EntityFrameworkCore;

namespace UserMicroservice;

public class UsersRepository : IUsersRepository
{
    private readonly UserDbContext _context;
    
    public UsersRepository(UserDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> CreateAsync(string name, string email, string passwordHashed)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = name,
            Email = email,
            PasswordHash = passwordHashed,
        };

        await _context.Users.AddAsync(user);

        var userRole = await _context.Roles
            .FirstOrDefaultAsync(r => r.Name == "User");

        await _context.UserRoles.AddAsync(new UserRole
        {
            UserId = user.Id,
            RoleId = userRole.Id
        });

        await _context.SaveChangesAsync();

        return user.Id;
    }
    
    public async Task<User?> GetAsync(Guid id)
    {
        return await _context.Users
            .Where(u => u.Id == id)
            .FirstOrDefaultAsync();
    }
    
    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _context.Users
            .Where(u => u.Email == email)
            .FirstOrDefaultAsync();
    }
    
    public async Task<Role?> GetRoleByUserIdAsync(Guid userId)
    {
        var role = await _context.UserRoles
            .Where(ur => ur.UserId == userId)
            .Join(_context.Roles,
                ur => ur.RoleId,
                r => r.Id,
                (ur, r) => r)
            .FirstOrDefaultAsync();

        return role;
    }
}