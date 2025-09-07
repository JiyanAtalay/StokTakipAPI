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
    public class WarehouseController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IHubContext<WarehouseHub> _hubContext;

        public WarehouseController(AppDbContext context, IHubContext<WarehouseHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var products = await _context.Warehouses.ToListAsync();
            return Ok(products);
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetWarehousesByUserId(string userId)
        {

            var userWarehouses = await _context.UserWarehouses.Where(uw => uw.UserId == userId).OrderBy(uw => uw.JoinedDate).ToListAsync();
            var warehouseIds = userWarehouses.Select(uw => uw.WarehouseId).ToList();
            // var warehouses = await _context.Warehouses.Where(w => w.UserId == userId).ToListAsync();
            var warehouses = await _context.Warehouses.Where(w => warehouseIds.Contains(w.Id)).ToListAsync();

            if (warehouses == null || warehouses.Count == 0)
            {
                return NotFound("Bu kullanıcıya ait depo bulunamadı.");
            }

            var warehouseDtos = userWarehouses.Select(uw =>
            {
                var w = warehouses.FirstOrDefault(x => x.Id == uw.WarehouseId);
                return new WarehouseWithRole
                {
                    Id = w?.Id,
                    Name = w?.Name,
                    UserId = w?.UserId,
                    Role = uw.Role
                };
            }).ToList();

            return Ok(warehouseDtos);
        }

        [HttpGet("warehouse/{warehouseId}/users")]
        public async Task<IActionResult> GetUsersByWarehouse(string warehouseId)
        {
            var userWarehouses = await _context.UserWarehouses.Where(uw => uw.WarehouseId == warehouseId).ToListAsync();

            if (userWarehouses == null) return NotFound("Depoda kullanıcı bulunamadı");

            var result = new List<WarehouseWithRole>();

            foreach (var uw in userWarehouses)
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == uw.UserId);

                if (user != null)
                {
                    result.Add(new WarehouseWithRole
                    {
                        Id = uw.Id,
                        Name = user.Email,
                        UserId = uw.UserId,
                        Role = uw.Role
                    });
                }
            }

            return Ok(result);
        }

        // POST api/values
        [HttpPost]
        public async Task<IActionResult> AddWarehouse([FromBody] WarehouseRequest newWarehouse)
        {
            if (newWarehouse == null || string.IsNullOrEmpty(newWarehouse.Name) || string.IsNullOrEmpty(newWarehouse.UserId))
            {
                return BadRequest("Geçersiz depo verisi.");
            }

            var warehouse = new WareHouse
            {
                Id = Guid.NewGuid().ToString(),
                Name = newWarehouse.Name,
                UserId = newWarehouse.UserId
            };

            var userWarehouse = new UserWarehouse
            {
                Id = Guid.NewGuid().ToString(),
                UserId = newWarehouse.UserId,
                WarehouseId = warehouse.Id,
                Role = "Owner",
                JoinedDate = DateTime.UtcNow
            };

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == newWarehouse.UserId);
            var activity = new WarehouseActivity
            {
                WarehouseId = warehouse.Id,
                UserId = warehouse.UserId,
                UserName = user.Email,
                ActionType = "Warehouse Created",
                Description = $"'{user.Email}' created the warehouse.",
                CreatedAt = DateTime.UtcNow
            };

            _context.Warehouses.Add(warehouse);
            _context.UserWarehouses.Add(userWarehouse);
            _context.WarehouseActivities.Add(activity);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Depo kaydı başarılı.", warehouseId = warehouse.Id });
        }

        [HttpPost("{warehouseId}/add-user")]
        public async Task<IActionResult> JoinWarehouse(string warehouseId, [FromBody] UserWarehouseRequest request)
        {
            var warehouse = await _context.Warehouses.FindAsync(warehouseId);
            if (warehouse == null) return NotFound("Depo bulunamadı.");

            var userExists = await _context.Users.AnyAsync(u => u.Id == request.UserId);
            if (!userExists) return NotFound("Kullanıcı bulunamadı.");

            var alreadyExists = await _context.UserWarehouses.AnyAsync(uw => uw.UserId == request.UserId && uw.WarehouseId == warehouseId);
            if (alreadyExists) return BadRequest("Kullanıcı zaten bu depoda mevcut.");

            var userWarehouse = new UserWarehouse
            {
                Id = Guid.NewGuid().ToString(),
                UserId = request.UserId,
                WarehouseId = warehouseId,
                Role = request.Role,
                JoinedDate = DateTime.UtcNow
            };

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == request.UserId);
            var activity = new WarehouseActivity
            {
                WarehouseId = warehouse.Id,
                UserId = warehouse.UserId,
                UserName = user.Email,
                ActionType = "User Joined",
                Description = $"'{user.Email}' joined the warehouse as {userWarehouse.Role}.",
                CreatedAt = DateTime.UtcNow
            };

            _context.UserWarehouses.Add(userWarehouse);
            _context.WarehouseActivities.Add(activity);
            await _context.SaveChangesAsync();

            await _hubContext.Clients.Group(warehouseId).SendAsync("UserJoined", warehouseId, request.UserId);
            await _hubContext.Clients.Group(warehouseId).SendAsync("ActivityAdded", warehouseId, activity);

            return Ok("Kullanıcı başarıyla depoya eklendi.");
        }

        [HttpPut("{warehouseId}/update-role")]
        public async Task<IActionResult> UpdateUserRole(string warehouseId, [FromBody] UserWarehouseRequest request)
        {
            var userWarehouse = await _context.UserWarehouses.FirstOrDefaultAsync(uw => uw.UserId == request.UserId && uw.WarehouseId == warehouseId);

            if (userWarehouse == null) return NotFound("Kullanıcı bu depoda bulunamadı.");

            if (string.IsNullOrWhiteSpace(request.Role)) return BadRequest("Yeni rol bilgisi boş olamaz.");

            var oldRole = userWarehouse.Role;
            userWarehouse.Role = request.Role;

            if (request.Role == "Owner")
            {
                var warehouse = await _context.Warehouses.FirstOrDefaultAsync(w => w.Id == warehouseId);
                if (warehouse != null)
                {
                    warehouse.UserId = request.UserId;
                }
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == request.UserId);
            var activity = new WarehouseActivity
            {
                WarehouseId = userWarehouse.WarehouseId,
                UserId = request.UserId,
                UserName = user.Email,
                ActionType = "Role Changed",
                Description = $"{user.Email}'s role changed from '{oldRole}' to '{request.Role}'.",
                CreatedAt = DateTime.UtcNow
            };

            _context.WarehouseActivities.Add(activity);
            await _context.SaveChangesAsync();
            await _hubContext.Clients.Group(warehouseId).SendAsync("RoleChanged", warehouseId, request.UserId, request.Role);
            await _hubContext.Clients.Group(warehouseId).SendAsync("ActivityAdded", warehouseId, activity);

            return Ok("Kullanıcının rolü başarıyla güncellendi.");
        }

        [HttpDelete("warehouse/{warehouseId}/user/{userId}")]
        public async Task<IActionResult> LeaveWarehouse(string warehouseId, string userId)
        {
            var userWarehouse = await _context.UserWarehouses.FirstOrDefaultAsync(uw => uw.UserId == userId && uw.WarehouseId == warehouseId);

            if (userWarehouse == null) return NotFound("User not found in this warehouse.");
            if (userWarehouse.Role == "Owner") return BadRequest("You cannot remove the owner of the warehouse.");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            var activity = new WarehouseActivity
            {
                WarehouseId = warehouseId,
                UserId = userId,
                UserName = user.Email,
                ActionType = "User Left",
                Description = $"'{user.Email}' left the warehouse.",
                CreatedAt = DateTime.UtcNow
            };

            _context.UserWarehouses.Remove(userWarehouse);
            _context.WarehouseActivities.Add(activity);
            await _context.SaveChangesAsync();
            await _hubContext.Clients.Group(warehouseId).SendAsync("UserRemoved", warehouseId, userId);
            await _hubContext.Clients.Group(warehouseId).SendAsync("ActivityAdded", warehouseId, activity);

            return Ok("Depodan başarıyla ayrıldınız");
        }

        // DELETE api/values/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            var warehouse = await _context.Warehouses.FindAsync(id);
            if (warehouse == null) return NotFound();

            var products = await _context.Products.Where(p => p.WarehouseId == id).ToListAsync();
            if (products != null)
            {
                foreach (var product in products)
                {
                    _context.Products.Remove(product);
                }
            }

            var userWarehouses = await _context.UserWarehouses.Where(uw => uw.WarehouseId == id).ToListAsync();

            if (userWarehouses != null)
            {
                foreach (var userWarehouse in userWarehouses)
                {
                    _context.UserWarehouses.Remove(userWarehouse);
                }
            }

            var activities = await _context.WarehouseActivities.Where(a => a.WarehouseId == id).ToListAsync();

            if (activities != null)
            {
                foreach (var a in activities)
                {
                    _context.WarehouseActivities.Remove(a);
                }
            }

            _context.Warehouses.Remove(warehouse);
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpGet("{warehouseId}/activities")]
        public async Task<IActionResult> GetWarehouseActivities(string warehouseId, int pageNumber = 1)
        {
            if (pageNumber <= 0) pageNumber = 1;

            var query = _context.WarehouseActivities.Where(a => a.WarehouseId == warehouseId).OrderByDescending(a => a.CreatedAt);

            var totalCount = await query.CountAsync();

            var activities = await query.Skip((pageNumber - 1) * 10).Take(10).ToListAsync();

            bool hasMore = (pageNumber * 10) <= totalCount;

            var result = new
            {
                Activities = activities,
                HasMore = hasMore
            };

            return Ok(result);
        }

        [HttpGet("{warehouseId}/export-products")]
        public async Task<IActionResult> ExportProductsToExcel(string warehouseId)
        {
            var warehouse = await _context.Warehouses.FirstOrDefaultAsync(w => w.Id == warehouseId);
            if (warehouse == null) return NotFound("Warehouse not found.");

            var products = await _context.Products
                .Where(p => p.WarehouseId == warehouseId)
                .ToListAsync();

            if (!products.Any())
                return NotFound("No products found in this warehouse.");

            using (var workbook = new ClosedXML.Excel.XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Products");

                worksheet.Cell(1, 1).Value = "Name";
                worksheet.Cell(1, 2).Value = "Quantity";
                worksheet.Cell(1, 3).Value = "Price";
                worksheet.Cell(1, 4).Value = "Category";
                worksheet.Cell(1, 5).Value = "Stock Alert";

                for (int i = 0; i < products.Count; i++)
                {
                    var product = products[i];
                    worksheet.Cell(i + 2, 1).Value = product.Name;
                    worksheet.Cell(i + 2, 2).Value = product.Quantity;
                    worksheet.Cell(i + 2, 3).Value = product.Price;
                    worksheet.Cell(i + 2, 4).Value = product.Category;
                    worksheet.Cell(i + 2, 5).Value = product.StockAlert;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    stream.Seek(0, SeekOrigin.Begin);

                    // Dosya adı: "warehouseName_products_yyyyMMdd_HHmmss.xlsx"
                    var fileName = $"{warehouse.Name}_products_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }
    }
}

