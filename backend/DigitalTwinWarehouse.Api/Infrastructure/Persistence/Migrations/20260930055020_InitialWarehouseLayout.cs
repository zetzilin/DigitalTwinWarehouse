using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialWarehouseLayout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "warehouses",
                columns: table => new
                {
                    warehouse_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    timezone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    state_version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_warehouses", x => x.warehouse_id);
                });

            migrationBuilder.CreateTable(
                name: "warehouse_groups",
                columns: table => new
                {
                    group_id = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    warehouse_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_warehouse_groups", x => x.group_id);
                    table.ForeignKey(
                        name: "FK_warehouse_groups_warehouses_warehouse_id",
                        column: x => x.warehouse_id,
                        principalTable: "warehouses",
                        principalColumn: "warehouse_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "racks",
                columns: table => new
                {
                    rack_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    group_id = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_racks", x => x.rack_id);
                    table.ForeignKey(
                        name: "FK_racks_warehouse_groups_group_id",
                        column: x => x.group_id,
                        principalTable: "warehouse_groups",
                        principalColumn: "group_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "slots",
                columns: table => new
                {
                    slot_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    rack_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    level_number = table.Column<int>(type: "integer", nullable: false),
                    position_number = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_slots", x => x.slot_id);
                    table.CheckConstraint("ck_slots_level_number", "level_number BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_slots_position_number", "position_number BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_slots_racks_rack_id",
                        column: x => x.rack_id,
                        principalTable: "racks",
                        principalColumn: "rack_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_racks_group_id_display_order",
                table: "racks",
                columns: new[] { "group_id", "display_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_slots_rack_id_level_number_position_number",
                table: "slots",
                columns: new[] { "rack_id", "level_number", "position_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_warehouse_groups_warehouse_id_display_order",
                table: "warehouse_groups",
                columns: new[] { "warehouse_id", "display_order" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "slots");

            migrationBuilder.DropTable(
                name: "racks");

            migrationBuilder.DropTable(
                name: "warehouse_groups");

            migrationBuilder.DropTable(
                name: "warehouses");
        }
    }
}
