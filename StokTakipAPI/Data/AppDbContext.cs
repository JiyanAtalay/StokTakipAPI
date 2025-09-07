using System;
using Microsoft.EntityFrameworkCore;
using StokTakipAPI.Models;

namespace StokTakipAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<WareHouse> Warehouses { get; set; }
        public DbSet<UserWarehouse> UserWarehouses { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<WarehouseActivity> WarehouseActivities { get; set; }
    }
}

