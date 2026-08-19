using ABCRetail.OrderSystem.Services;
using ABCRetail.OrderSystem.Interfaces;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddAuthentication("CookieAuth")
    .AddCookie("CookieAuth", options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });
builder.Services.AddAuthorization();

// that's the exact bug that caused the ArgumentNullException earlier in this project.
var connectionString = builder.Configuration["AzureStorage:ConnectionString"]
    ?? throw new InvalidOperationException(
        "AzureStorage:ConnectionString is not configured in appsettings.json / User Secrets.");

builder.Services.AddHttpClient();
builder.Services.AddHttpClient("FunctionBridge");

builder.Services.AddSingleton<ITableStorageService>(sp =>
    new TableStorageService(connectionString, sp.GetRequiredService<ILogger<TableStorageService>>()));
builder.Services.AddSingleton<IBlobStorageService>(new BlobStorageService(connectionString));
builder.Services.AddSingleton<IQueueStorageService>(new QueueStorageService(connectionString));
builder.Services.AddSingleton<IFileStorageService>(new FileStorageService(connectionString));
builder.Services.AddSingleton<IProductService>(sp =>
    new ProductService(connectionString, sp.GetRequiredService<ILogger<ProductService>>()));
builder.Services.AddSingleton<IOrderService>(new OrderService(connectionString));
builder.Services.AddScoped<ISeasonalEventService>(_ => new SeasonalEventService(connectionString));

builder.Services.AddScoped<IFunctionBridgeService>(sp => new FunctionBridgeService(
    sp.GetRequiredService<IHttpClientFactory>(),
    sp.GetRequiredService<ILogger<FunctionBridgeService>>(),
    sp.GetRequiredService<IConfiguration>(),
    sp.GetRequiredService<IFileStorageService>()));

var app = builder.Build();

await DataSeeder.SeedAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseSession();          // before auth — session must exist by the time controllers run
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Storefront}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();