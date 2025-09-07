using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using StokTakipAPI.Data;
using StokTakipAPI.Hubs;
using StokTakipAPI.Models;
using StokTakipAPI.Models.DTOs;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace StokTakipAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IHubContext<WarehouseHub> _hubContext;

        public ProductsController(AppDbContext context, IHubContext<WarehouseHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        // GET: api/products
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var products = await _context.Products.ToListAsync();
            return Ok(products);
        }

        // GET: api/products/1
        [HttpGet("{warehouseId}")]
        public async Task<IActionResult> GetById(string WareHouseId)
        {
            var products = await _context.Products.Where(p => p.WarehouseId == WareHouseId).ToListAsync();

            if (products == null || products.Count == 0)
                return NotFound("Bu depoya ait ürün bulunamadı.");

            return Ok(products);
        }

        // POST: api/products
        [HttpPost]
        public async Task<IActionResult> Add(string userId, [FromBody] ProductRequest newProduct)
        {
            var product = new Product
            {
                Id = Guid.NewGuid().ToString(),
                Name = newProduct.Name,
                Quantity = newProduct.Quantity,
                Price = newProduct.Price,
                WarehouseId = newProduct.WarehouseId,
                Category = newProduct.Category,
                StockAlert = newProduct.StockAlert
            };

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            var activity = new WarehouseActivity
            {
                WarehouseId = newProduct.WarehouseId,
                UserId = userId,
                UserName = user.Email,
                ActionType = "Product Added",
                Description = $"'{newProduct.Name}' was added the warehouse.",
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            _context.WarehouseActivities.Add(activity);
            await _context.SaveChangesAsync();
            await _hubContext.Clients.Group(newProduct.WarehouseId).SendAsync("ProductAdded", newProduct.WarehouseId, product.Id);
            await _hubContext.Clients.Group(newProduct.WarehouseId).SendAsync("ActivityAdded", newProduct.WarehouseId, activity);
            return Ok(product);
        }

        // PUT: api/products/1
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, string userId, [FromBody] ProductRequest updatedProduct)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            product.Name = updatedProduct.Name;
            product.Quantity = updatedProduct.Quantity;
            product.Price = updatedProduct.Price;
            product.Category = updatedProduct.Category;
            product.StockAlert = updatedProduct.StockAlert;

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            var activity = new WarehouseActivity
            {
                WarehouseId = updatedProduct.WarehouseId,
                UserId = userId,
                UserName = user.Email,
                ActionType = "Product Updated",
                Description = $"'{updatedProduct.Name}' was updated.",
                CreatedAt = DateTime.UtcNow
            };

            _context.WarehouseActivities.Add(activity);
            
            await _context.SaveChangesAsync();
            await _hubContext.Clients.Group(updatedProduct.WarehouseId).SendAsync("ProductUpdated", updatedProduct.WarehouseId, product.Id);
            await _hubContext.Clients.Group(updatedProduct.WarehouseId).SendAsync("ActivityAdded", updatedProduct.WarehouseId, activity);
            return Ok(product);
        }

        // DELETE: api/products/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id, string userId)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            var activity = new WarehouseActivity
            {
                WarehouseId = product.WarehouseId,
                UserId = userId,
                UserName = user.Email,
                ActionType = "Product Deleted",
                Description = $"'{product.Name}' was deleted from the warehouse.",
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Remove(product);
            _context.WarehouseActivities.Add(activity);
            await _context.SaveChangesAsync();
            await _hubContext.Clients.Group(product.WarehouseId).SendAsync("ProductDeleted", product.WarehouseId, product.Id);
            await _hubContext.Clients.Group(product.WarehouseId).SendAsync("ActivityAdded", product.WarehouseId, activity);
            return Ok();
        }

        [HttpGet("sort")]
        public async Task<IActionResult> GetSorted(string WareHouseId, string sortBy = "name", string order = "asc")
        {
            var products = await _context.Products.Where(p => p.WarehouseId == WareHouseId).ToListAsync();
            if (products == null) return NotFound();

            switch(sortBy.ToLower())
            {
                case "name":
                    products = order.ToLower() == "desc" ? products.OrderByDescending(p => p.Name).ToList() : products.OrderBy(p => p.Name).ToList();
                    break;
                case "quantity":
                    products = order.ToLower() == "desc" ? products.OrderByDescending(p => p.Quantity).ToList() : products.OrderBy(p => p.Quantity).ToList();
                    break;
                case "price":
                    products = order.ToLower() == "desc" ? products.OrderByDescending(p => p.Price).ToList() : products.OrderBy(p => p.Price).ToList();
                    break;
                case "category":
                    products = order.ToLower() == "desc" ? products.OrderByDescending(p => p.Category).ToList() : products.OrderBy(p => p.Category).ToList();
                    break;
                case "stock":
                    products = order.ToLower() == "desc" ? products.OrderByDescending(p => p.StockAlert > p.Quantity).ThenBy(p => p.Name).ToList() : products.OrderBy(p => p.StockAlert > p.Quantity).ThenBy(p => p.Name).ToList();
                    break;
                default :
                    products = products.OrderBy(p => p.Name).ToList();
                    break;

            }

            return Ok(products);
        }
    }
}

