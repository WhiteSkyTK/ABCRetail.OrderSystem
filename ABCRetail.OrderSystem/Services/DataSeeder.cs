using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Services
{
    public static class DataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;

            await SeedSeasonalEventsAsync(sp);
            await SeedProductsAsync(sp); 
        }

        private static async Task SeedProductsAsync(IServiceProvider sp)
        {
            var svc = sp.GetRequiredService<IProductService>();
            if ((await svc.GetAllProductsAsync()).Any()) return;
            var products = new[] {
        new Product{Name="Xbox Series X",Category="Gaming Console",Price=9999,StockQuantity=15,Description="1TB, 4K gaming console."},
        new Product{Name="PlayStation 5",Category="Gaming Console",Price=11499,StockQuantity=8,Description="Next-gen gaming, ultra-fast SSD."},
        new Product{Name="iPhone 16 Pro",Category="Smartphone",Price=24999,StockQuantity=20,Description="256GB, titanium design."},
        new Product{Name="Samsung Galaxy S25 Ultra",Category="Smartphone",Price=18999,StockQuantity=12,Description="200MP camera, S Pen included."},
        new Product{Name="MacBook Air M3",Category="Laptop",Price=29999,StockQuantity=10,Description="15-inch, 256GB SSD."},
        new Product{Name="Dell XPS 13",Category="Laptop",Price=21999,StockQuantity=7,Description="13-inch, Intel Core Ultra."},
        new Product{Name="Sony WH-1000XM5",Category="Audio",Price=4999,StockQuantity=25,Description="Noise-cancelling headphones."},
        new Product{Name="JBL Flip 6",Category="Audio",Price=1899,StockQuantity=30,Description="Portable Bluetooth speaker."},
        new Product{Name="Samsung 55\" QLED TV",Category="TV & Display",Price=12999,StockQuantity=6,Description="4K QLED smart TV."},
        new Product{Name="USB-C Hub 7-in-1",Category="Accessories",Price=599,StockQuantity=50,Description="Multi-port adapter."},
        new Product{Name="Ninja Air Fryer",Category="Small Appliances",Price=2499,StockQuantity=14,Description="5.5L digital air fryer."},
        new Product{Name="Apple Watch Series 10",Category="Wearables",Price=8999,StockQuantity=18,Description="GPS, 45mm."}
    };
            foreach (var p in products) await svc.AddProductAsync(p);
        }

        private static async Task SeedSeasonalEventsAsync(IServiceProvider sp)
        {
            var svc = sp.GetRequiredService<ISeasonalEventService>();
            var existing = await svc.GetAllEventsAsync();
            if (existing.Any()) return;   // only seed once

            var events = new[]
            {
                new SeasonalEvent
                {
                    Title           = "Black Friday 2026",
                    Slogan          = "The biggest sale of the year — up to 60% off top electronics!",
                    Description     = "Deals on Xbox, PlayStation, Samsung, Apple and more.",
                    Theme           = "blackfriday",
                    BadgeText       = "BLACK FRIDAY",
                    DiscountPercent = 60,
                    StartDate       = new DateTimeOffset(2026, 11, 27, 0, 0, 0, TimeSpan.Zero),
                    EndDate         = new DateTimeOffset(2026, 11, 30, 23, 59, 59, TimeSpan.Zero),
                    IsActive        = true
                },
                new SeasonalEvent
                {
                    Title           = "Christmas 2026",
                    Slogan          = "Give the gift of tech — festive deals on all categories.",
                    Description     = "Free delivery on orders over R2,000 during the festive season.",
                    Theme           = "christmas",
                    BadgeText       = "XMAS DEALS",
                    DiscountPercent = 25,
                    StartDate       = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero),
                    EndDate         = new DateTimeOffset(2026, 12, 31, 23, 59, 59, TimeSpan.Zero),
                    IsActive        = true
                },
                new SeasonalEvent
                {
                    Title           = "New Year 2027",
                    Slogan          = "New year, new tech — start 2027 right.",
                    Theme           = "newyear",
                    BadgeText       = "NEW YEAR SALE",
                    DiscountPercent = 15,
                    StartDate       = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
                    EndDate         = new DateTimeOffset(2027, 1, 7, 23, 59, 59, TimeSpan.Zero),
                    IsActive        = true
                },
                new SeasonalEvent
                {
                    Title           = "Freedom Day Sale",
                    Slogan          = "Celebrating 30 years of freedom — exclusive SA deals.",
                    Theme           = "freedomday",
                    BadgeText       = "FREEDOM SALE",
                    DiscountPercent = 27,
                    StartDate       = new DateTimeOffset(2027, 4, 27, 0, 0, 0, TimeSpan.Zero),
                    EndDate         = new DateTimeOffset(2027, 4, 27, 23, 59, 59, TimeSpan.Zero),
                    IsActive        = true
                },
                new SeasonalEvent
                {
                    Title           = "Women's Day Special",
                    Slogan          = "Celebrating the women of South Africa — special offers inside.",
                    Theme           = "womensday",
                    BadgeText       = "WOMEN'S DAY",
                    DiscountPercent = 20,
                    StartDate       = new DateTimeOffset(2026, 8, 9, 0, 0, 0, TimeSpan.Zero),
                    EndDate         = new DateTimeOffset(2026, 8, 9, 23, 59, 59, TimeSpan.Zero),
                    IsActive        = true
                },
                new SeasonalEvent
                {
                    Title           = "Heritage Day Tech Braai",
                    Slogan          = "Proudly South African — braai season tech deals.",
                    Theme           = "heritage",
                    BadgeText       = "HERITAGE DAY",
                    DiscountPercent = 24,
                    StartDate       = new DateTimeOffset(2026, 9, 24, 0, 0, 0, TimeSpan.Zero),
                    EndDate         = new DateTimeOffset(2026, 9, 24, 23, 59, 59, TimeSpan.Zero),
                    IsActive        = true
                }
            };

            foreach (var evt in events)
                await svc.AddEventAsync(evt);
        }
    }
}