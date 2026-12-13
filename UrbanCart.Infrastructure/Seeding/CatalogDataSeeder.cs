using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using UrbanCart.Domain.Common;
using UrbanCart.Domain.Contracts;
using UrbanCart.Domain.Entities.Products;
using UrbanCart.Infrastructure.Data;

namespace UrbanCart.Infrastructure.Seeding
{
    internal class CatalogDataSeeder(StoreDbContext dbContext, ILogger<CatalogDataSeeder> logger) : IDataSeeder
    {
        public async Task SeedDataAsync(CancellationToken ct = default)
        {
            try
            {
                var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync(ct);
                if (pendingMigrations.Any())
                    await dbContext.Database.MigrateAsync(ct);

                var seedRoot = Path.Combine(AppContext.BaseDirectory, "DataSeed");
                await SeedIfEmptyAsync<ProductBrand, int>(seedRoot, "brands.json", ct);
                await SeedIfEmptyAsync<ProductType, int>(seedRoot, "types.json", ct);
                await SeedIfEmptyAsync<Product, int>(seedRoot, "products.json", ct);

                var result = await dbContext.SaveChangesAsync(ct);
                logger.LogInformation(result > 0 ? "{Count} rows seeded." : "Database already seeded.", result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Data seeding failed.");
            }
        }

        private async Task SeedIfEmptyAsync<T, TKey>(string rootPath, string fileName, CancellationToken ct) where T : BaseEntity<TKey>
        {
            if (await dbContext.Set<T>().AnyAsync(ct))
                return;

            var filePath = Path.Combine(rootPath, fileName);
            if (!File.Exists(filePath))
            {
                logger.LogWarning("Seed file {File} not found.", fileName);
                return;
            }

            await using var stream = File.OpenRead(filePath);
            var items = await JsonSerializer.DeserializeAsync<List<T>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, ct);
            if (items is { Count: > 0 })
                await dbContext.Set<T>().AddRangeAsync(items, ct);
        }
    }
}
