using System.Data;
using Microsoft.Data.SqlClient;
using AdoNetDataService.Api.Models;

namespace AdoNetDataService.Api.Data;

public class ProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string not found.");
    }

    // 1. Disconnected Model: SqlDataAdapter + DataSet for read-heavy endpoint
    public List<Product> GetAllProductsDisconnected()
    {
        var products = new List<Product>();
        const string query = "SELECT Id, Name, Price, Stock FROM Products";

        using var connection = new SqlConnection(_connectionString);
        using var adapter = new SqlDataAdapter(query, connection);
        var dataSet = new DataSet();

        // Fill opens and closes the connection automatically
        adapter.Fill(dataSet, "Products");

        if (dataSet.Tables["Products"] is DataTable table)
        {
            foreach (DataRow row in table.Rows)
            {
                products.Add(new Product
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Name = row["Name"].ToString() ?? string.Empty,
                    Price = Convert.ToDecimal(row["Price"]),
                    Stock = Convert.ToInt32(row["Stock"])
                });
            }
        }

        return products;
    }

    // 2. Connected Model: SqlConnection + SqlCommand with Parameterized Query
    public async Task<Product?> GetProductByIdConnectedAsync(int id)
    {
        const string query = "SELECT Id, Name, Price, Stock FROM Products WHERE Id = @Id";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new Product
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Price = reader.GetDecimal(2),
                Stock = reader.GetInt32(3)
            };
        }

        return null;
    }

    // 3. Transaction Handling: Modifies two tables atomically
    public async Task<int> CreateProductWithAuditAsync(Product product)
    {
        const string insertProductSql = @"
            INSERT INTO Products (Name, Price, Stock) 
            OUTPUT INSERTED.Id 
            VALUES (@Name, @Price, @Stock)";

        const string insertAuditSql = @"
            INSERT INTO AuditLogs (Action) 
            VALUES (@Action)";

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            // Step A: Insert Product
            await using var productCmd = new SqlCommand(insertProductSql, connection, transaction);
            productCmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = product.Name;
            productCmd.Parameters.Add("@Price", SqlDbType.Decimal).Value = product.Price;
            productCmd.Parameters.Add("@Stock", SqlDbType.Int).Value = product.Stock;

            var newId = (int)(await productCmd.ExecuteScalarAsync() ?? 0);

            // Step B: Insert Audit Log
            await using var auditCmd = new SqlCommand(insertAuditSql, connection, transaction);
            auditCmd.Parameters.Add("@Action", SqlDbType.NVarChar, 255).Value = $"Created product ID {newId}: {product.Name}";
            await auditCmd.ExecuteNonQueryAsync();

            // Commit both operations together
            await transaction.CommitAsync();
            return newId;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // 4. Connected Update with Parameterized Query
    public async Task<bool> UpdateStockAsync(int id, int newStock)
    {
        const string query = "UPDATE Products SET Stock = @Stock WHERE Id = @Id";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(query, connection);
        command.Parameters.Add("@Stock", SqlDbType.Int).Value = newStock;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        int rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }
}
