using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tokseed.Api.DTOs;
using Tokseed.Api.Interfaces;

namespace Tokseed.Api.Controllers;

[ApiController, Route("api/categories")]
public sealed class CategoriesController(ICategoryService categories) : ControllerBase
{
    [HttpGet]
    public Task<List<CategoryResult>> List(CancellationToken token) => categories.List(token);

    [HttpGet("{id:int}")]
    public Task<CategoryResult> Get(int id, CancellationToken token) => categories.Get(id, token);

    [HttpPost, Authorize(Policy = "ManageCategories")]
    public async Task<ActionResult<CategoryResult>> Create(CategoryInput input, CancellationToken token)
    {
        var category = await categories.Create(input, token);
        return CreatedAtAction(nameof(Get), new { category.Id }, category);
    }

    [HttpPut("{id:int}"), Authorize(Policy = "ManageCategories")]
    public async Task<IActionResult> Update(int id, CategoryInput input, CancellationToken token)
    {
        await categories.Update(id, input, token);
        return NoContent();
    }

    [HttpDelete("{id:int}"), Authorize(Policy = "ManageCategories")]
    public async Task<IActionResult> Delete(int id, CancellationToken token)
    {
        await categories.Delete(id, token);
        return NoContent();
    }
}
