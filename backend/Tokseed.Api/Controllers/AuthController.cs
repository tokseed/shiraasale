using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tokseed.Api.DTOs;
using Tokseed.Api.Services;

namespace Tokseed.Api.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(AccountService accounts) : ControllerBase
{
    [HttpGet("csrf"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Csrf([FromServices] IAntiforgery antiforgery) =>
        Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [HttpPost("register"), EnableRateLimiting("credentials")]
    public async Task<ActionResult<AccountResult>> Register(Registration input) =>
        StatusCode(201, await accounts.Register(input));

    [HttpPost("login"), EnableRateLimiting("credentials")]
    public Task<AccountResult> Login(Credentials input) => accounts.Login(input);

    [HttpGet("me"), Authorize]
    public Task<AccountResult> Me() => accounts.Current(User);

    [HttpPut("me"), Authorize]
    public Task<AccountResult> Update(ProfileInput input) => accounts.UpdateProfile(User, input);

    [HttpPost("forgot-password"), EnableRateLimiting("credentials")]
    public async Task<IActionResult> Forgot(ResetEmail input, CancellationToken token)
    {
        await accounts.SendReset(input, token);
        return Accepted(new { message = "Если адрес зарегистрирован, запрос на восстановление принят." });
    }

    [HttpPost("reset-password"), EnableRateLimiting("credentials")]
    public async Task<IActionResult> Reset(PasswordReset input)
    {
        await accounts.Reset(input);
        return NoContent();
    }

    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout()
    {
        await accounts.Logout();
        return NoContent();
    }
}
