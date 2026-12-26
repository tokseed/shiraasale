using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tokseed.Api.Models;
using Tokseed.Api.Services;

namespace Tokseed.Api.Controllers;

[ApiController, Authorize, Route("api/marketplace")]
public sealed class MarketplaceController(MarketplaceService marketplace) : ControllerBase
{
    private string AccountId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("favorites")]
    public Task<List<SavedProduct>> Favorites(CancellationToken token) => marketplace.Favorites(AccountId, token);

    [HttpGet("favorites/{id:int}")]
    public Task<bool> Favorite(int id, CancellationToken token) => marketplace.IsFavorite(AccountId, id, token);

    [HttpPut("favorites/{id:int}")]
    public async Task<IActionResult> SaveFavorite(int id, CancellationToken token)
    {
        await marketplace.Save(AccountId, id, MarketplaceActionKind.Favorite, token);
        return NoContent();
    }

    [HttpDelete("favorites/{id:int}")]
    public async Task<IActionResult> RemoveFavorite(int id, CancellationToken token)
    {
        await marketplace.RemoveFavorite(AccountId, id, token);
        return NoContent();
    }

    [HttpGet("purchase-requests")]
    public Task<List<PurchaseInquiry>> PurchaseRequests(CancellationToken token) => marketplace.PurchaseRequests(AccountId, token);

    [HttpPut("purchase-requests/{id:int}")]
    public async Task<IActionResult> RequestPurchase(int id, CancellationToken token)
    {
        await marketplace.Save(AccountId, id, MarketplaceActionKind.PurchaseRequest, token);
        return NoContent();
    }
}
