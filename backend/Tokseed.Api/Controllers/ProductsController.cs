using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tokseed.Api.DTOs;
using Tokseed.Api.Interfaces;
using Tokseed.Api.Services;

namespace Tokseed.Api.Controllers;

[ApiController, Route("api/products")]
public sealed class ProductsController(IProductService products) : ControllerBase
{
    private string? Seller => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet]
    public async Task<List<ProductResult>> List([FromQuery] ProductQuery filter, CancellationToken token)
    {
        var (items, total) = await products.List(filter, null, token);
        if (total.HasValue) Response.Headers["X-Total-Count"] = total.Value.ToString();
        return items;
    }

    [HttpGet("mine"), Authorize]
    public async Task<List<ProductResult>> Mine(CancellationToken token) =>
        (await products.List(new(), Seller, token)).Items;

    [HttpGet("{id:int}")]
    public Task<ProductResult> Get(int id, CancellationToken token) => products.Get(id, token);

    [HttpPost, Authorize(Policy = "ManageProducts")]
    public async Task<ActionResult<ProductResult>> Create(ProductInput input, CancellationToken token)
    {
        var product = await products.Create(input, Seller, token);
        return CreatedAtAction(nameof(Get), new { product.Id }, product);
    }

    [HttpPut("{id:int}"), Authorize(Policy = "ManageProducts")]
    public async Task<IActionResult> Update(int id, ProductInput input, CancellationToken token)
    {
        await products.Update(id, input, Seller, token);
        return NoContent();
    }

    [HttpGet("{id:int}/seller")]
    public Task<SellerResult> GetSeller(int id, CancellationToken token) => products.Seller(id, token);

    [HttpGet("{id:int}/photo")]
    public async Task<IActionResult> Photo(int id, [FromServices] PhotoService photos, CancellationToken token) =>
        File(await photos.Get(id, token), "image/jpeg");

    [HttpPost("{id:int}/photo"), Authorize, RequestSizeLimit(PhotoService.Limit + 65536)]
    public async Task<IActionResult> Upload(int id, IFormFile file, [FromServices] PhotoService photos, CancellationToken token)
    {
        await photos.Upload(id, Seller!, file, token);
        return NoContent();
    }

    [HttpDelete("{id:int}"), Authorize(Policy = "ManageProducts")]
    public async Task<IActionResult> Delete(int id, CancellationToken token)
    {
        await products.Delete(id, Seller, token);
        return NoContent();
    }
}
