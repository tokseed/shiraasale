using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Tokseed.Api.Data;
using Tokseed.Api.Models;

namespace Tokseed.Api.Migrations;

[DbContext(typeof(CatalogDb))]
public sealed class CatalogDbSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder builder) => MarketplaceActions.BuildModel(builder);
}
