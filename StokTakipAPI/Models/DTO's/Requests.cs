using System;
namespace StokTakipAPI.Models.DTOs
{
    public class UserRequest
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }

    public class WarehouseRequest
    {
        public string Name { get; set; }
        public string UserId { get; set; }
    }

    public class UserWarehouseRequest
    {
        public string UserId { get; set; }
        public string Role { get; set; } // "Owner", "Manager", "Viewer"
    }

    public class ProductRequest
    {
        public string Name { get; set; }
        public int Quantity { get; set; }
        public double Price { get; set; }
        public string WarehouseId { get; set; }
        public string Category { get; set; }
        public int StockAlert { get; set; }
    }

    public class WarehouseWithRole
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string UserId { get; set; }
        public string Role { get; set; }
    }
}

