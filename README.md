# ABC Retail — Cloud Portal

An ASP.NET Core MVC e-commerce web application built for a cloud computing module, demonstrating integration with multiple Azure storage services and Azure Functions.

## Overview

ABC Retail is a two-part project:

- **Project 1** — a storefront and admin web app (`ABCRetail.OrderSystem`) using Azure Table Storage, Blob Storage, Queue Storage, and File Storage.
- **Project 2** — extends Project 1 by adding four background Azure Functions (`ABCRetail.Functions`) that mirror and support the app's core operations, plus a written discussion on Azure Event Hubs and Azure Service Bus.

The app supports both **guest and registered customer checkout** and a full **admin back office** for managing products, customers, orders, seasonal promotions, and system logs.

## Features

### Customer-facing
- Browse and search the product catalogue by category
- Shopping cart with quantity management
- Guest checkout or registered account checkout (with autofill from saved profile)
- Order history and tracking with live status progress
- Order cancellation and shipping detail edits (while order is still pending/processing)
- Seasonal promotional banners with automatic discount pricing

### Admin
- Product catalogue management (create/edit/delete, image upload or gallery picker)
- Order management — view, update status, delete
- Live order processing queue (Azure Queue Storage)
- Customer management (Azure Table Storage)
- Image gallery (Azure Blob Storage)
- System logs (Azure File Storage), including manual log entries and bulk download
- Seasonal event management (create/edit/activate/deactivate promotional campaigns)
- Dashboard with live counts across all four Azure storage services

## Tech Stack

- **Framework:** ASP.NET Core MVC (.NET 8+)
- **Authentication:** Cookie-based auth with role-based access (Admin / Customer)
- **Storage:** Azure Table Storage, Azure Blob Storage, Azure Queue Storage, Azure File Storage
- **Background processing:** Azure Functions (isolated worker model)
- **Frontend:** Bootstrap 5, Bootstrap Icons, vanilla JS, AOS scroll animations

## Project Structure

```
ABCRetail.OrderSystem/       # Main MVC web app
├── Controllers/              # Account, AdminProduct, Cart, Customer, Home, Image, Log, Order, Storefront
├── Models/                   # Entity models (Product, Order, CustomerProfile, SeasonalEvent, etc.)
├── Services/                 # Azure storage service implementations
├── Interfaces/                # Service contracts
├── Views/
└── wwwroot/                  # site.css, site.js

ABCRetail.Functions/          # Azure Functions (isolated worker)
├── StoreCustomerProfile      # Writes customer records to Table Storage
├── UploadProductMedia        # Writes product images to Blob Storage
├── ProcessOrderTransaction   # Writes order messages to Queue Storage
└── ArchiveSystemLog          # Appends log entries to File Storage
```

## Getting Started

### Prerequisites
- .NET 8 SDK
- An Azure Storage account (or the [Azurite storage emulator](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) for local development)
- Azure Functions Core Tools (to run `ABCRetail.Functions` locally)

### Configuration

Add your storage connection string to `appsettings.json` or User Secrets in `ABCRetail.OrderSystem`:

```json
{
  "AzureStorage": {
    "ConnectionString": "<your-connection-string>"
  },
  "AzureFunctions": {
    "BaseUrl": "http://localhost:7071/api/"
  }
}
```

The Functions project reads its storage connection from the `AzureWebJobsStorage` environment variable / `local.settings.json`.

### Running locally

```bash
# Run the Functions project first (background services)
cd ABCRetail.Functions
func start

# In a separate terminal, run the web app
cd ABCRetail.OrderSystem
dotnet run
```

The app seeds a sample product catalogue and seasonal events on first run if the corresponding tables are empty.

### Default admin login

| Field | Value |
|---|---|
| Username | `admin` |
| Password | `Admin@2026` |

> Admin credentials are hardcoded for this project — see `AccountController.cs` to change them.

## Deployment

The web app is deployed to **Azure App Service**.

- **Live URL:** _[https://st10296818-cje0azbufzcaeffj.centralindia-01.azurewebsites.net](https://st10296818-cje0azbufzcaeffj.centralindia-01.azurewebsites.net)_
- Tested locally via `dotnet run` and confirmed working identically on the deployed App Service instance.

## Architecture Notes

- Each admin/controller action writes directly to its primary Azure storage service, then calls the matching Azure Function in the background via `FunctionBridgeService` — primary storage writes are never blocked by a Function call failure.
- Order status changes are tracked in Table Storage; the Queue view is a live feed of order activity rather than a mirror of order status.
- Seasonal event product associations are stored as a comma-separated string (`ProductIdsCsv`) rather than a list property, since the Azure Table SDK cannot serialize collection types.

## Author

ST10296818 — IIE Rosebank College, Advanced Diploma in Application Development
