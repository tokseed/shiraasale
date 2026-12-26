using System.ComponentModel.DataAnnotations;

namespace Tokseed.Api.DTOs;

public class Credentials
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";

    [Required, StringLength(128)]
    public string Password { get; set; } = "";
}

public sealed class Registration : Credentials
{
    [Required, StringLength(60)]
    public string Name { get; set; } = "";

    [Required, Compare(nameof(Password)), StringLength(128)]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class ProfileInput
{
    [Required, StringLength(60)]
    public string Name { get; set; } = "";
}

public sealed class ResetEmail
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";
}

public sealed class PasswordReset : Credentials
{
    [Required, StringLength(2048)]
    public string Token { get; set; } = "";

    [Required, Compare(nameof(Password)), StringLength(128)]
    public string ConfirmPassword { get; set; } = "";
}

public sealed record SellerResult(string Name);

public sealed record AccountResult(string Id, string Name, string Email, bool Administrator);
