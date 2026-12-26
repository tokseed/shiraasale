using Microsoft.AspNetCore.Identity;

namespace Tokseed.Api.Models;

public sealed class Account : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public bool IsAdministrator { get; set; }
}

public sealed class ProductPhoto
{
    public int ProductId { get; set; }
    public byte[] Bytes { get; set; } = [];
}
