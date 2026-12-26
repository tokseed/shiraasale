using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Tokseed.Api.Models;

namespace Tokseed.Api.Services;

public sealed class AccountClaims(UserManager<Account> users, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<Account>(users, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Account account)
    {
        var identity = await base.GenerateClaimsAsync(account);
        if (account.IsAdministrator) identity.AddClaim(new Claim(identity.RoleClaimType, "Administrator"));
        return identity;
    }
}
