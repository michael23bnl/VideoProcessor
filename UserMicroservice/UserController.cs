using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserMicroservice.DTO;

namespace UserMicroservice;

[ApiController]
[Route("[controller]")]
public class UserController : ControllerBase
{
    private readonly IUsersService _usersService;
    
    public UserController(IUsersService usersService)
    {
        _usersService = usersService;
    }
    
    [HttpPost("register")]
    public async Task<Guid> RegisterAsync([FromBody] RegisterRequest request)
    {
        return await _usersService
            .RegisterUserAsync(request.Name, request.Email, request.Password);
    }
    
    [HttpPost("login")]
    public async Task<ActionResult> LoginAsync([FromBody] LoginRequest request)
    {
        var result = await _usersService
            .VerifyUserPasswordAsync(request.Email, request.Password);

        if (result.Item2 is null)
        {
            return NotFound();
        }

        var userRole = await _usersService.GetRoleByUserIdAsync(result.Item2.Id);
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, result.Item2.Id.ToString()),
            new Claim(ClaimTypes.Role, userRole!.Name)
        };
        var claimsIdentity = new ClaimsIdentity(claims, "Cookies");
        
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity));
        
        return Ok();
    }
    
    [HttpGet("logout")]
    public async Task<ActionResult> LogoutAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        
        return Ok();
    }
    
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult> GetMe()
    {
        var id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var user = await _usersService.GetUserAsync(Guid.Parse(id!));
        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        
        return Ok(new
        {
            id,
            role,
            user.Name,
            user.Email,
        });
    }
}