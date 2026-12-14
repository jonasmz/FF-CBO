using BuenaOnda.Application.Catalog;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure.Catalog;

internal static class CatalogRegistration
{
    public static IServiceCollection AddCatalogAdapters(this IServiceCollection services)
    {
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IMenuItemRepository, MenuItemRepository>();
        services.AddScoped<IMenuItemImageStore, MenuItemImageStore>();
        services.AddScoped<IComboImageStore, ComboImageStore>();
        services.AddScoped<IComboRepository, ComboRepository>();
        services.AddScoped<IDiningTableRepository, DiningTableRepository>();

        return services;
    }
}
