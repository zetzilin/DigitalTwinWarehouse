using DigitalTwinWarehouse.Api.Domain.Warehouses;
using Microsoft.EntityFrameworkCore;

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence.Seeding;

public static class WarehouseLayoutSeeder
{
    public static async Task SeedAsync(
        WarehouseDbContext db,
        CancellationToken cancellationToken = default)
    {
        const string warehouseId = "WH-001";

        if (!await db.Warehouses.AnyAsync(
                warehouse => warehouse.WarehouseId == warehouseId,
                cancellationToken))
        {
            var now = DateTimeOffset.UtcNow;

            db.Warehouses.Add(new Warehouse
            {
                WarehouseId = warehouseId,
                Name = "Main Warehouse",
                TimeZone = "Asia/Singapore",
                Status = WarehouseStatus.Active,
                StateVersion = 1,
                CreatedAt = now,
                UpdatedAt = now
            });

            await db.SaveChangesAsync(cancellationToken);
        }

        for (var number = 1; number <= 3; number++)
        {
            var groupId = $"G{number}";

            if (await db.WarehouseGroups.AnyAsync(
                    group => group.GroupId == groupId,
                    cancellationToken))
            {
                continue;
            }

            db.WarehouseGroups.Add(new WarehouseGroup
            {
                GroupId = groupId,
                WarehouseId = warehouseId,
                DisplayOrder = number
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        var existingRackIds = new HashSet<string>(
            await db.Racks
                .Select(rack => rack.RackId)
                .ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        for (var groupNumber = 1; groupNumber <= 3; groupNumber++)
        {
            var groupId = $"G{groupNumber}";

            for (var rackNumber = 1; rackNumber <= 8; rackNumber++)
            {
                var rackId = $"{groupId}-R{rackNumber:00}";

                if (!existingRackIds.Add(rackId))
                {
                    continue;
                }

                db.Racks.Add(new Rack
                {
                    RackId = rackId,
                    GroupId = groupId,
                    DisplayOrder = rackNumber
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        var existingSlotIds = new HashSet<string>(
            await db.Slots
                .Select(slot => slot.SlotId)
                .ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        for (var groupNumber = 1; groupNumber <= 3; groupNumber++)
        {
            for (var rackNumber = 1; rackNumber <= 8; rackNumber++)
            {
                var rackId = $"G{groupNumber}-R{rackNumber:00}";

                for (var level = 1; level <= 5; level++)
                {
                    for (var position = 1; position <= 3; position++)
                    {
                        var slotId =
                            $"{rackId}-L{level:00}-P{position:00}";

                        if (!existingSlotIds.Add(slotId))
                        {
                            continue;
                        }

                        db.Slots.Add(new Slot
                        {
                            SlotId = slotId,
                            RackId = rackId,
                            LevelNumber = level,
                            PositionNumber = position,
                            Status = SlotStatus.Active
                        });
                    }
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);

                if (!await db.Boxes.AnyAsync(
                box => box.BoxId == "BOX-000002",
                cancellationToken))
        {
            var now = DateTimeOffset.UtcNow;

            db.Boxes.Add(new Box
            {
                BoxId = "BOX-000002",
                WarehouseId = warehouseId,
                CurrentSlotId = "G3-R05-L03-P02",
                DisplayName = "Test Box 2",
                Quantity = 10,
                Status = BoxStatus.Stored,
                Version = 1,
                CreatedAt = now,
                UpdatedAt = now
            });

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}