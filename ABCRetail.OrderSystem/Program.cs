// Program.cs
using ABCRetail.OrderSystem.Services;
using ABCRetail.OrderSystem.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Cookie authentication — WIP: swap hardcoded users for Azure Table lookup later
builder.Services.AddAuthentication("CookieAuth")
    .AddCookie("CookieAuth", options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });
builder.Services.AddAuthorization();

// Retrieve the connection string — throws a clear error immediately if missing
var connectionString = builder.Configuration["AzureStorage:ConnectionString"]
    ?? throw new InvalidOperationException(
        "AzureStorage:ConnectionString is not configured in appsettings.json.");

// Register all four Azure Storage services as Singletons.
// Singletons are the correct lifetime here — Azure SDK clients are thread-safe
// and reusing one instance prevents socket exhaustion under load.
builder.Services.AddSingleton<ITableStorageService>(new TableStorageService(connectionString));
builder.Services.AddSingleton<IBlobStorageService>(new BlobStorageService(connectionString));
builder.Services.AddSingleton<IQueueStorageService>(new QueueStorageService(connectionString));
builder.Services.AddSingleton<IFileStorageService>(new FileStorageService(connectionString));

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
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();