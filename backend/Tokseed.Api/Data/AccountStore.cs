using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Tokseed.Api.Models;

namespace Tokseed.Api.Data;

public sealed class AccountStore(CatalogDb db, IdentityErrorDescriber errors) :
    IUserPasswordStore<Account>, IUserEmailStore<Account>, IUserSecurityStampStore<Account>
{
    public async Task<IdentityResult> CreateAsync(Account account, CancellationToken token)
    {
        db.Accounts.Add(account);
        return await Save(account, token);
    }

    public Task<IdentityResult> UpdateAsync(Account account, CancellationToken token)
    {
        db.Entry(account).Property(item => item.ConcurrencyStamp).OriginalValue = account.ConcurrencyStamp;
        account.ConcurrencyStamp = Guid.NewGuid().ToString();
        db.Accounts.Update(account);
        return Save(account, token);
    }

    public Task<IdentityResult> DeleteAsync(Account account, CancellationToken token)
    {
        db.Accounts.Remove(account);
        return Save(account, token);
    }

    public async Task<Account?> FindByIdAsync(string id, CancellationToken token) =>
        await db.Accounts.FindAsync([id], token);

    public Task<Account?> FindByNameAsync(string normalizedName, CancellationToken token) =>
        db.Accounts.SingleOrDefaultAsync(account => account.NormalizedUserName == normalizedName, token);

    public Task<Account?> FindByEmailAsync(string normalizedEmail, CancellationToken token) =>
        db.Accounts.SingleOrDefaultAsync(account => account.NormalizedEmail == normalizedEmail, token);

    public Task<string> GetUserIdAsync(Account account, CancellationToken token) => Task.FromResult(account.Id);
    public Task<string?> GetUserNameAsync(Account account, CancellationToken token) => Task.FromResult(account.UserName);
    public Task<string?> GetNormalizedUserNameAsync(Account account, CancellationToken token) => Task.FromResult(account.NormalizedUserName);
    public Task<string?> GetPasswordHashAsync(Account account, CancellationToken token) => Task.FromResult(account.PasswordHash);
    public Task<bool> HasPasswordAsync(Account account, CancellationToken token) => Task.FromResult(account.PasswordHash != null);
    public Task<string?> GetEmailAsync(Account account, CancellationToken token) => Task.FromResult(account.Email);
    public Task<bool> GetEmailConfirmedAsync(Account account, CancellationToken token) => Task.FromResult(account.EmailConfirmed);
    public Task<string?> GetNormalizedEmailAsync(Account account, CancellationToken token) => Task.FromResult(account.NormalizedEmail);
    public Task<string?> GetSecurityStampAsync(Account account, CancellationToken token) => Task.FromResult(account.SecurityStamp);
    public Task SetUserNameAsync(Account account, string? value, CancellationToken token) { account.UserName = value; return Task.CompletedTask; }
    public Task SetNormalizedUserNameAsync(Account account, string? value, CancellationToken token) { account.NormalizedUserName = value; return Task.CompletedTask; }
    public Task SetPasswordHashAsync(Account account, string? value, CancellationToken token) { account.PasswordHash = value; return Task.CompletedTask; }
    public Task SetEmailAsync(Account account, string? value, CancellationToken token) { account.Email = value; return Task.CompletedTask; }
    public Task SetEmailConfirmedAsync(Account account, bool value, CancellationToken token) { account.EmailConfirmed = value; return Task.CompletedTask; }
    public Task SetNormalizedEmailAsync(Account account, string? value, CancellationToken token) { account.NormalizedEmail = value; return Task.CompletedTask; }
    public Task SetSecurityStampAsync(Account account, string value, CancellationToken token) { account.SecurityStamp = value; return Task.CompletedTask; }
    public void Dispose() { }

    private async Task<IdentityResult> Save(Account account, CancellationToken token)
    {
        try
        {
            await db.SaveChangesAsync(token);
            return IdentityResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return IdentityResult.Failed(errors.ConcurrencyFailure());
        }
        catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            return IdentityResult.Failed(errors.DuplicateUserName(account.UserName ?? ""));
        }
    }
}
