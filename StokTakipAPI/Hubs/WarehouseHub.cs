using System;
using Microsoft.AspNetCore.SignalR;
using StokTakipAPI.Models;

namespace StokTakipAPI.Hubs
{
	public class WarehouseHub : Hub
	{
        public async Task SendActivity(string warehouseId, string actionType, string description)
        {
            await Clients.Group(warehouseId).SendAsync("ReceiveActivity", warehouseId, actionType, description);
        }

        public async Task JoinWarehouseGroup(string warehouseId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, warehouseId);
        }

        public async Task JoinWarehouse(string warehouseId, string userId)
        {
            await Clients.Group(warehouseId).SendAsync("UserJoined", warehouseId, userId);
        }

        public async Task ProductUpdated(string warehouseId, string productId)
        {
            await Clients.Group(warehouseId).SendAsync("ProductUpdated", warehouseId, productId);
        }

        public async Task ProductAdded(string warehouseId, string productId)
        {
            await Clients.Group(warehouseId).SendAsync("ProductAdded", warehouseId, productId);
        }

        public async Task ProductDeleted(string warehouseId, string productId)
        {
            await Clients.Group(warehouseId).SendAsync("ProductDeleted", warehouseId, productId);
        }

        public async Task RoleChanged(string warehouseId, string userId, string newRole)
        {
            await Clients.Group(warehouseId).SendAsync("RoleChanged", warehouseId, userId, newRole);
        }

        public async Task UserRemoved(string warehouseId, string userId)
        {
            await Clients.Group(warehouseId).SendAsync("UserRemoved", warehouseId, userId);
        }

        public async Task ActivityAdded(string warehouseId, WarehouseActivity warehouseActivity)
        {
            await Clients.Group(warehouseId).SendAsync("ActivityAdded", warehouseId, warehouseActivity);
        }
    }
}

