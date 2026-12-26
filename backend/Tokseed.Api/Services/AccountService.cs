using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Tokseed.Api.DTOs;
using Tokseed.Api.Exceptions;
using Tokseed.Api.Models;

namespace Tokseed.Api.Services;

public sealed class AccountService(UserManager<Account> accounts, SignInManager<Account> signIn, PasswordResetMail mail)
{
    public async Task<AccountResult> Register(Registration input)
    {
        var email = input.Email.Trim();
        var account = new Account { Email = email, UserName = email, DisplayName = input.Name.Trim() };
        var result = await accounts.CreateAsync(account, input.Password);
        if (!result.Succeeded)
        {
            var status = result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName") ? 409 : 400;
            throw new ApiException(status, string.Join(" ", result.Errors.Select(error => error.Description)));
        }
        await signIn.SignInAsync(account, isPersistent: false);
        return ToResult(account);
    }

    public async Task<AccountResult> Login(Credentials input)
    {
        var account = await accounts.FindByEmailAsync(input.Email.Trim());
        if (account == null || !(await signIn.PasswordSignInAsync(account, input.Password, false, false)).Succeeded)
            throw new ApiException(401, "Incorrect email or password.");

        return ToResult(account);
    }

    public async Task<AccountResult> Current(ClaimsPrincipal principal) =>
        ToResult(await accounts.GetUserAsync(principal) ?? throw new ApiException(401, "Sign in again."));

    public async Task<AccountResult> UpdateProfile(ClaimsPrincipal principal, ProfileInput input)
    {
        var account = await accounts.GetUserAsync(principal) ?? throw new ApiException(401, "Войдите снова.");
        account.DisplayName = input.Name.Trim();
        if (!(await accounts.UpdateAsync(account)).Succeeded)
            throw new ApiException(409, "Профиль изменился. Обновите страницу и повторите.");
        return ToResult(account);
    }

    public async Task SendReset(ResetEmail input, CancellationToken token)
    {
        mail.RequireConfiguration();
        var account = await accounts.FindByEmailAsync(input.Email.Trim());
        if (account == null) return;
        await mail.Send(account.Email!, await accounts.GeneratePasswordResetTokenAsync(account), token);
    }

    public async Task Reset(PasswordReset input)
    {
        var account = await accounts.FindByEmailAsync(input.Email.Trim());
        if (account == null || !(await accounts.ResetPasswordAsync(account, input.Token, input.Password)).Succeeded)
            throw new ApiException(400, "Ссылка недействительна или пароль не соответствует требованиям.");
    }

    public Task Logout() => signIn.SignOutAsync();

    private static AccountResult ToResult(Account account) =>
        new(account.Id, account.DisplayName, account.Email!, account.IsAdministrator);
}
