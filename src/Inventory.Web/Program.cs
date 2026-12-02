using Inventory.Web.Data;
using Inventory.Web.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Inventory")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddRazorPages();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStatusCodePagesWithReExecute("/Error", "?code={0}");
app.UseRouting();
app.MapRazorPages();

await DatabaseInitializer.InitializeAsync(app.Services);

app.Run();
