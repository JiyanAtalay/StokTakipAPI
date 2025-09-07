using System;
namespace StokTakipAPI.Models
{

    public class User
    {
        public string Id { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string Salt { get; set; }
    }

	public class WareHouse
	{
		public string Id { get; set; }
		public string Name { get; set; }
		public string UserId { get; set; }
    }

    
     public class UserWarehouse
     {
        public string Id { get; set; }
        public string UserId { get; set; }
        public string WarehouseId { get; set; }
        public string Role { get; set; } // "Owner", "Manager", "Viewer"
        public DateTime JoinedDate { get; set; }
     }

    public class Product
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public double Price { get; set; }
        public string WarehouseId { get; set; }
        public string Category { get; set; }
        public int StockAlert { get; set; }
    }

    public class WarehouseActivity
    {
        public int Id { get; set; }
        public string WarehouseId { get; set; } 
        public string UserId { get; set; }
        public string UserName { get; set; }
        public string ActionType { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

