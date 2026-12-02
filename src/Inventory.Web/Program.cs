var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Inventory")));
builder.Services.InjectedServices();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddRazorPages();

var app = builder.Build();
app.UseExceptionHandler("/Error");
/*if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}*/

app.UseStatusCodePagesWithReExecute("/Error", "?code={0}");
app.UseRouting();
app.MapRazorPages();

await DatabaseInitializer.InitializeAsync(app.Services);

app.Run();
