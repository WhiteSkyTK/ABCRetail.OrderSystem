// Program.cs
using ABCRetail.OrderSystem.Services;
using ABCRetail.OrderSystem.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// Cookie authentication — WIP: swap hardcoded users for Azure Table lookup later
builder.Services.AddAuthentication("CookieAuth")
    .AddCookie("CookieAuth", options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });
builder.Services.AddAuthorization();

// Retrieve the connection string securely
var connectionString = builder.Configuration.GetSection("AzureStorage")["ConnectionString"];

// Add HttpClient for the whole application
builder.Services.AddHttpClient();

// Register the Storage Services so they can pull HttpClient automatically
builder.Services.AddSingleton<ITableStorageService>(sp =>
    new TableStorageService(
        connectionString,
        sp.GetRequiredService<ILogger<TableStorageService>>()));

builder.Services.AddSingleton<IBlobStorageService>(
    new BlobStorageService(connectionString));   // no logger needed here

builder.Services.AddSingleton<IQueueStorageService>(
    new QueueStorageService(connectionString));  // no logger needed here

builder.Services.AddSingleton<IFileStorageService>(
    new FileStorageService(connectionString));   // no logger needed here

builder.Services.AddSingleton<IProductService>(sp =>
    new ProductService(
        connectionString,
        sp.GetRequiredService<ILogger<ProductService>>()));

builder.Services.AddSingleton<IOrderService>(
    new OrderService(connectionString));
builder.Services.AddSingleton<ISeasonalEventService>(new SeasonalEventService(connectionString));
builder.Services.AddHttpClient("FunctionBridge");
builder.Services.AddScoped<IFunctionBridgeService, FunctionBridgeService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication(); // reads the cookie first
app.UseAuthorization();  // then checks if the user is allowed 
app.UseSession();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Storefront}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();