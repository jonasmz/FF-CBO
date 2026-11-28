using BuenaOnda.Application.Inventory;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure.Inventory;

internal static class InventoryRegistration
{
    public static IServiceCollection AddInventoryAdapters(this IServiceCollection services)
    {
        services.AddScoped<IIngredientRepository, IngredientRepository>();
        services.AddScoped<IStockLedger, StockLedger>();
        services.AddScoped<IRecipeRepository, RecipeRepository>();

        return services;
    }
}
