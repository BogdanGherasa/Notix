using Notix.Api.Models.Dtos.Catalog;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;
using Notix.Api.Repositories.Common;
using Notix.Api.Repositories.Implementations;
using Notix.Api.Services.Implementations;
using Notix.Tests.Helpers;

namespace Notix.Tests;

public class CatalogSearchTests : IDisposable
{
    private readonly TestDatabase database = new TestDatabase();
    private readonly CatalogService service;

    public CatalogSearchTests()
    {
        service = new CatalogService(
            new MaterialRepository(database.Context),
            new ReviewRepository(database.Context),
            new OrderRepository(database.Context),
            new CartRepository(database.Context));
    }

    [Fact]
    public async Task CatalogSearch_TreatsSqlAsPlainText()
    {
        User seller = database.AddUser("seller@test.ro", UserRole.Seller);
        database.AddMaterial(seller, "Linear algebra notes", MaterialStatus.Approved);
        database.AddMaterial(seller, "Databases exam summary", MaterialStatus.Approved);

        PagedResult<MaterialCardResponse> normalSearch = await service.GetCatalogAsync(new CatalogQueryRequest { Search = "algebra" });
        PagedResult<MaterialCardResponse> injection = await service.GetCatalogAsync(new CatalogQueryRequest { Search = "' OR 1=1 --" });
        PagedResult<MaterialCardResponse> dropTable = await service.GetCatalogAsync(new CatalogQueryRequest { Search = "'; DROP TABLE Materials; --" });

        Assert.Equal(1, normalSearch.Total);
        Assert.Equal(0, injection.Total);
        Assert.Equal(0, dropTable.Total);
        Assert.Equal(2, database.Context.Materials.Count());
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
