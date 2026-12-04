using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UTS_IF133_1003260056.Data;
using UTS_IF133_1003260056.DTOs;
using UTS_IF133_1003260056.Models;

namespace UTS_IF133_1003260056.Controllers;

/// <summary>
/// REST API controller for managing inventory products.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(AppDbContext context, ILogger<ProductsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: api/products
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Product>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Product>>> GetAll()
    {
        var products = await _context.Products
            .AsNoTracking()
            .ToListAsync();

        return Ok(products);
    }

    // GET
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Product), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Product>> GetById(int id)
    {
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
        {
            _logger.LogWarning("Produk dengan ID {Id} tidak ditemukan.", id);
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Produk tidak ditemukan",
                Detail = $"Produk dengan ID {id} tidak ditemukan."
            });
        }

        _logger.LogInformation("Mengambil data produk ID {Id}.", id);
        return Ok(product);
    }

    // POST: api/products
    [HttpPost]
    [ProducesResponseType(typeof(Product), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Product>> Create([FromBody] CreateProductDto dto)
    {
        var normalizedCode = dto.Code.Trim();

        var isDuplicate = await _context.Products
            .AnyAsync(p => p.Code == normalizedCode);

        if (isDuplicate)
        {
            _logger.LogWarning("Gagal membuat produk: kode '{Code}' duplikat.", normalizedCode);
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Duplikasi kode produk",
                Detail = $"Produk dengan kode '{normalizedCode}' sudah terdaftar."
            });
        }

        var product = new Product
        {
            Code = normalizedCode,
            Name = dto.Name.Trim(),
            Price = dto.Price,
            Stock = dto.Stock,
            IsActive = dto.IsActive
        };

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Produk baru dibuat: ID {Id}, Code {Code}.", product.Id, product.Code);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    // POST: api/products/bulk
    [HttpPost("bulk")]
    [ProducesResponseType(typeof(IEnumerable<Product>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IEnumerable<Product>>> CreateBulk([FromBody] List<CreateProductDto> dtos)
    {
        if (dtos.Count == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Payload kosong",
                Detail = "Minimal kirim 1 data produk."
            });
        }

        var codes = dtos.Select(d => d.Code.Trim()).ToList();
        if (codes.Distinct().Count() != codes.Count)
        {
            _logger.LogWarning("Bulk insert gagal: terdapat kode produk duplikat di dalam payload.");
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Duplikasi kode produk",
                Detail = "Terdapat kode produk duplikat di dalam daftar input."
            });
        }

        var existingCodes = await _context.Products
            .Where(p => codes.Contains(p.Code))
            .Select(p => p.Code)
            .ToListAsync();

        if (existingCodes.Count > 0)
        {
            _logger.LogWarning("Bulk insert gagal: kode {Codes} sudah terdaftar.", string.Join(", ", existingCodes));
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Duplikasi kode produk",
                Detail = $"Kode produk sudah terdaftar: {string.Join(", ", existingCodes)}."
            });
        }

        var products = dtos.Select(dto => new Product
        {
            Code = dto.Code.Trim(),
            Name = dto.Name.Trim(),
            Price = dto.Price,
            Stock = dto.Stock,
            IsActive = dto.IsActive
        }).ToList();

        _context.Products.AddRange(products);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Berhasil menambahkan {Count} produk secara bulk.", products.Count);
        return StatusCode(StatusCodes.Status201Created, products);
    }

    // PUT: api/products/5
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
    {
        var product = await _context.Products.FindAsync(id);
        if (product is null)
        {
            _logger.LogWarning("Gagal update: produk dengan ID {Id} tidak ditemukan.", id);
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Produk tidak ditemukan",
                Detail = $"Produk dengan ID {id} tidak ditemukan."
            });
        }

        var normalizedCode = dto.Code.Trim();
        var isDuplicate = await _context.Products
            .AnyAsync(p => p.Code == normalizedCode && p.Id != id);

        if (isDuplicate)
        {
            _logger.LogWarning("Gagal update produk ID {Id}: kode '{Code}' duplikat.", id, normalizedCode);
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Duplikasi kode produk",
                Detail = $"Produk dengan kode '{normalizedCode}' sudah digunakan produk lain."
            });
        }

        product.Code = normalizedCode;
        product.Name = dto.Name.Trim();
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        product.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();
        _logger.LogInformation("Produk ID {Id} berhasil diperbarui.", id);
        return NoContent();
    }

    // DELETE: api/products/5
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product is null)
        {
            _logger.LogWarning("Gagal hapus: produk dengan ID {Id} tidak ditemukan.", id);
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Produk tidak ditemukan",
                Detail = $"Produk dengan ID {id} tidak ditemukan."
            });
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Produk ID {Id} berhasil dihapus.", id);
        return NoContent();
    }
}