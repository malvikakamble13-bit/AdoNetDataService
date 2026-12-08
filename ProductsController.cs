using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using AdoNetDataService.Api.Data;
using AdoNetDataService.Api.Models;

namespace AdoNetDataService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly ProductRepository _repository;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheDuration;
    private const string AllProductsCacheKey = "AllProductsList";

    public ProductsController(
        ProductRepository repository, 
        IMemoryCache cache, 
        IConfiguration configuration)
    {
        _repository = repository;
        _cache = cache;
        int minutes = configuration.GetValue<int>("CacheSettings:ExpirationMinutes", 5);
        _cacheDuration = TimeSpan.FromMinutes(minutes);
    }

    // Endpoint 1: GET /api/products (Disconnected + Memory Cache)
    [HttpGet]
    public IActionResult GetAll()
    {
        if (!_cache.TryGetValue(AllProductsCacheKey, out List<Product>? products))
        {
            products = _repository.GetAllProductsDisconnected();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(_cacheDuration);

            _cache.Set(AllProductsCacheKey, products, cacheOptions);
        }

        return Ok(products);
    }

    // Endpoint 2: GET /api/products/{id} (Connected)
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _repository.GetProductByIdConnectedAsync(id);
        if (product is null) return NotFound(new { Message = $"Product {id} not found." });

        return Ok(product);
    }

    // Endpoint 3: POST /api/products (Transactional Multi-Table Write)
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Product product)
    {
        if (string.IsNullOrWhiteSpace(product.Name) || product.Price < 0)
            return BadRequest("Invalid product data.");

        int createdId = await _repository.CreateProductWithAuditAsync(product);
        product.Id = createdId;

        // Invalidate cache so next GET reflects the new product
        _cache.Remove(AllProductsCacheKey);

        return CreatedAtAction(nameof(GetById), new { id = createdId }, product);
    }

    // Endpoint 4: PATCH /api/products/{id}/stock (Connected Parameterized Update)
    [HttpPatch("{id:int}/stock")]
    public async Task<IActionResult> UpdateStock(int id, [FromBody] int stock)
    {
        bool updated = await _repository.UpdateStockAsync(id, stock);
        if (!updated) return NotFound();

        _cache.Remove(AllProductsCacheKey);
        return NoContent();
    }
}
