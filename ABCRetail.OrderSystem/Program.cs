using ABCRetail.OrderSystem.Services;
using ABCRetail.OrderSystem.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// 1. Retrieve the connection string securely
<<<<<<< Updated upstream
// Use colon syntax to safely fetch the nested configuration
var connectionString = builder.Configuration["AzureStorage:ConnectionString"]
    ?? throw new InvalidOperationException("AzureStorage:ConnectionString is not configured in appsettings.json.");
=======
var connectionString = builder.Configuration.GetSection("AzureStorage")["ConnectionString"];
>>>>>>> Stashed changes

// 2. Register the Storage Services as Singletons 
// (Singletons are preferred for Azure clients to prevent socket exhaustion)
builder.Services.AddSingleton<ITableStorageService>(new TableStorageService(connectionString));
builder.Services.AddSingleton<IBlobStorageService>(new BlobStorageService(connectionString));
builder.Services.AddSingleton<IQueueStorageService>(new QueueStorageService(connectionString));
builder.Services.AddSingleton<IFileStorageService>(new FileStorageService(connectionString));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
