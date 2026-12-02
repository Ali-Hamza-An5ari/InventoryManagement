namespace Inventory.Web;

public static class DependencyInjection
{
    public static void InjectedServices(this IServiceCollection services)
    {
        
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IInventoryService, InventoryService>();
    }
}