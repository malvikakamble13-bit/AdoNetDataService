# AdoNetDataService
Reusable ASP.NET Core Web API data service implementing connected and disconnected ADO.NET models, atomic SQL transactions, parameterized queries, and in-memory caching.
# Custom ADO.NET Data Service with Caching and Web API Endpoints

A reusable ASP.NET Core Web API (.NET 8) demonstrating low-level data access using both **connected** and **disconnected** ADO.NET models, atomic multi-table **SQL transactions**, parameterized queries, and **in-memory caching**.

## Project Structure

```text
AdoNetDataService/
├── AdoNetDataService.Api/
│   ├── Controllers/
│   │   └── ProductsController.cs    # REST endpoints & IMemoryCache logic
│   ├── Data/
│   │   └── ProductRepository.cs     # Connected, disconnected & transactional ADO.NET
│   ├── Models/
│   │   └── Product.cs               # Data model
│   ├── Database/
│   │   └── init.sql                 # SQL Server schema & seed script
│   ├── appsettings.json             # Connection string & cache expiration config
│   └── Program.cs                   # DI & Swagger configuration
├── .gitignore
└── README.md
```

## Key Features Implemented

* **Connected Model (`SqlConnection`, `SqlCommand`, `SqlDataReader`):** Used for parameterized single-item lookups (`GET /api/products/{id}`) and stock updates (`PATCH /api/products/{id}/stock`) to prevent SQL injection.
* **Disconnected Model (`SqlDataAdapter`, `DataSet`):** Used for read-heavy collection retrieval (`GET /api/products`) so database connections close immediately after filling the in-memory `DataSet`.
* **Atomic Transactions (`SqlTransaction`):** Wraps product creation (`Products` table) and audit logging (`AuditLogs` table) in a single transaction with automatic rollback on failure.
* **Configurable Caching (`IMemoryCache`):** Caches `GET /api/products` responses using an expiration duration defined in `appsettings.json` (`CacheSettings:ExpirationMinutes`) and automatically invalidates the cache on write operations.

## Setup & Running Instructions

### Prerequisites
* [.NET 8 SDK](https://microsoft.com)
* SQL Server / SQL Server Express / LocalDB

### 1. Initialize the Database
1. Open SQL Server Management Studio (SSMS) or Azure Data Studio.
2. Run the script located at `AdoNetDataService.Api/Database/init.sql` to create `InventoryDb`, the `Products` and `AuditLogs` tables, and sample records.
3. Update the `DefaultConnection` string in `AdoNetDataService.Api/appsettings.json` if your SQL Server instance name differs from `localhost`.

### 2. Run the Web API
```bash
cd AdoNetDataService.Api
dotnet restore
dotnet run
```
Once running, open your browser to the Swagger UI URL shown in the terminal (typically `https://localhost:<port>/swagger`).

## API Endpoints & Test Examples

| Method | Endpoint | Description | ADO.NET / Caching Mechanism |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/products` | Retrieve all products | Disconnected (`SqlDataAdapter` + `DataSet`) + `IMemoryCache` |
| `GET` | `/api/products/{id}` | Retrieve a single product | Connected (`SqlCommand` + `SqlDataReader`, parameterized) |
| `POST` | `/api/products` | Create product & log audit entry | Connected + `SqlTransaction` (multi-table atomic commit) |
| `PATCH` | `/api/products/{id}/stock` | Update product stock count | Connected (`ExecuteNonQueryAsync`, parameterized) |

### Sample `POST` Request Body
```json
{
  "name": "USB-C Docking Station",
  "price": 129.99,
  "stock": 35
}
```
