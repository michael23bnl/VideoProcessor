using Moq;
using UserMicroservice;
using Xunit;

namespace Tests.UserMicroservice.Tests;

public class UsersServiceTests
{
    private readonly Mock<IUsersRepository> _repositoryMock;
    private readonly Mock<IPasswordHasher> _passwordHasherMock;
    private readonly UsersService _service;

    public UsersServiceTests()
    {
        _repositoryMock = new Mock<IUsersRepository>();
        _passwordHasherMock = new Mock<IPasswordHasher>();

        _service = new UsersService(
            _repositoryMock.Object,
            _passwordHasherMock.Object);
    }

    [Fact]
    public async Task RegisterUserAsync_ShouldCreateUser()
    {
        var userId = Guid.NewGuid();

        _repositoryMock
            .Setup(x => x.GetByEmailAsync("test@mail.com"))
            .ReturnsAsync((User?)null);

        _passwordHasherMock
            .Setup(x => x.Generate("password"))
            .Returns("hashed-password");

        _repositoryMock
            .Setup(x => x.CreateAsync(
                "John",
                "test@mail.com",
                "hashed-password"))
            .ReturnsAsync(userId);

        var result = await _service.RegisterUserAsync(
            "John",
            "test@mail.com",
            "password");

        Xunit.Assert.Equal(userId, result);
    }

    [Fact]
    public async Task RegisterUserAsync_WhenUserExists_ShouldReturnEmptyGuid()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = "John",
            Email = "test@mail.com",
            PasswordHash = "hashed-password"
        };

        _repositoryMock
            .Setup(x => x.GetByEmailAsync("test@mail.com"))
            .ReturnsAsync(user);

        var result = await _service.RegisterUserAsync(
            "John",
            "test@mail.com",
            "password");

        Xunit.Assert.Equal(Guid.Empty, result);
    }

    [Fact]
    public async Task VerifyUserPasswordAsync_ShouldReturnUser()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = "John",
            Email = "test@mail.com",
            PasswordHash = "hashed-password"
        };

        _repositoryMock
            .Setup(x => x.GetByEmailAsync("test@mail.com"))
            .ReturnsAsync(user);

        _passwordHasherMock
            .Setup(x => x.Verify("password", "hashed-password"))
            .Returns(true);

        var result = await _service.VerifyUserPasswordAsync(
            "test@mail.com",
            "password");

        Xunit.Assert.True(result.Item1);
        Xunit.Assert.Equal(user, result.Item2);
    }

    [Fact]
    public async Task GetRoleByUserIdAsync_ShouldReturnRole()
    {
        var userId = Guid.NewGuid();

        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = "User"
        };

        _repositoryMock
            .Setup(x => x.GetRoleByUserIdAsync(userId))
            .ReturnsAsync(role);

        var result = await _service.GetRoleByUserIdAsync(userId);

        Xunit.Assert.Equal(role, result);
    }

    [Fact]
    public async Task GetUserAsync_ShouldReturnUser()
    {
        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            Name = "John",
            Email = "test@mail.com",
            PasswordHash = "hashed-password"
        };

        _repositoryMock
            .Setup(x => x.GetAsync(userId))
            .ReturnsAsync(user);

        var result = await _service.GetUserAsync(userId);

        Xunit.Assert.Equal(user, result);
    }
}