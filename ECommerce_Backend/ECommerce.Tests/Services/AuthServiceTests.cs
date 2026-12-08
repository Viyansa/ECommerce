using System.IdentityModel.Tokens.Jwt;
using System.Linq.Expressions;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;
using ECommerce.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Moq;

namespace ECommerce.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IGenericRepository<User>> _users = new();
    private readonly PasswordHasher<User> _passwordHasher = new();
    private readonly IConfiguration _configuration;
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "ECommerce.Tests",
                ["Jwt:Audience"] = "ECommerce.Tests",
                ["Jwt:SigningKey"] = "Test-Only-Signing-Key-With-Sufficient-Length-2026",
                ["Jwt:ExpirationMinutes"] = "60"
            })
            .Build();
        _service = new AuthService(_users.Object, _passwordHasher, _configuration);
    }

    [Fact]
    public async Task RegisterAsync_CreatesCustomerWithHashedPassword()
    {
        _users.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<User, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _users.Setup(repository => repository.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, _) => user.UserId = 42)
            .Returns(Task.CompletedTask);

        var response = await _service.RegisterAsync(new RegisterRequest
        {
            Name = "Casey",
            Email = "casey@example.com",
            Password = "Customer@123"
        });

        Assert.Equal("Casey", response.Name);
        Assert.Equal("Customer", response.Role);
        Assert.False(string.IsNullOrWhiteSpace(response.Token));
        _users.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_RejectsDuplicateEmail()
    {
        _users.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<User, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.RegisterAsync(new RegisterRequest
        {
            Name = "Casey",
            Email = "casey@example.com",
            Password = "Customer@123"
        }));
    }

    [Theory]
    [InlineData("bad")]
    [InlineData("lowercase1")]
    [InlineData("ALLUPPERCASE1")]
    [InlineData("NoNumbersHere")]
    public async Task RegisterAsync_RejectsInvalidPassword(string password)
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() => _service.RegisterAsync(new RegisterRequest
        {
            Name = "Casey",
            Email = "casey@example.com",
            Password = password
        }));
    }

    [Fact]
    public async Task LoginAsync_ReturnsTokenWithUserIdentityAndRole()
    {
        var user = new User
        {
            UserId = 7,
            Name = "Admin",
            Email = "admin@example.com",
            Role = "Admin",
            IsActive = true
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, "Admin@123");
        _users.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { user });

        var response = await _service.LoginAsync(new LoginRequest
        {
            Email = "admin@example.com",
            Password = "Admin@123"
        });

        var token = new JwtSecurityTokenHandler().ReadJwtToken(response.Token);
        Assert.Equal("7", token.Subject);
        Assert.Contains(token.Claims, claim => claim.Value == "Admin");
    }

    [Fact]
    public async Task LoginAsync_RejectsIncorrectPassword()
    {
        var user = ActiveUser();
        user.PasswordHash = _passwordHasher.HashPassword(user, "Customer@123");
        _users.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { user });

        await Assert.ThrowsAsync<BusinessValidationException>(() => _service.LoginAsync(new LoginRequest
        {
            Email = user.Email,
            Password = "Wrong@123"
        }));
    }

    [Fact]
    public async Task LoginAsync_RejectsUnknownEmail()
    {
        _users.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<User>());

        await Assert.ThrowsAsync<BusinessValidationException>(() => _service.LoginAsync(new LoginRequest
        {
            Email = "missing@example.com",
            Password = "Customer@123"
        }));
    }

    [Fact]
    public async Task LoginAsync_RejectsInactiveUser()
    {
        var user = ActiveUser();
        user.IsActive = false;
        user.PasswordHash = _passwordHasher.HashPassword(user, "Customer@123");
        _users.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { user });

        await Assert.ThrowsAsync<BusinessValidationException>(() => _service.LoginAsync(new LoginRequest
        {
            Email = user.Email,
            Password = "Customer@123"
        }));
    }

    private static User ActiveUser() => new()
    {
        UserId = 8,
        Name = "Customer",
        Email = "customer@example.com",
        Role = "Customer",
        IsActive = true
    };
}
