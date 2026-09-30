using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOperationRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "operation_requests",
                columns: table => new
                {
                    request_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    warehouse_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    operation_type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    box_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    from_slot_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    to_slot_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    quantity = table.Column<int>(type: "integer", nullable: true),
                    display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    reason = table.Column<string>(type: "text", nullable: true),
                    requested_by = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    reviewed_by = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    rejection_reason = table.Column<string>(type: "text", nullable: true),
                    idempotency_key = table.Column<Guid>(type: "uuid", nullable: false),
                    expected_warehouse_version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    applied_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_operation_requests", x => x.request_id);
                    table.CheckConstraint("ck_operation_requests_quantity", "(operation_type = 'Inbound' AND quantity IS NOT NULL AND quantity > 0) OR (operation_type IN ('Move', 'Outbound') AND quantity IS NULL)");
                    table.ForeignKey(
                        name: "FK_operation_requests_slots_from_slot_id",
                        column: x => x.from_slot_id,
                        principalTable: "slots",
                        principalColumn: "slot_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_operation_requests_slots_to_slot_id",
                        column: x => x.to_slot_id,
                        principalTable: "slots",
                        principalColumn: "slot_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_operation_requests_warehouses_warehouse_id",
                        column: x => x.warehouse_id,
                        principalTable: "warehouses",
                        principalColumn: "warehouse_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_operation_requests_from_slot_id",
                table: "operation_requests",
                column: "from_slot_id");

            migrationBuilder.CreateIndex(
                name: "IX_operation_requests_requested_by_idempotency_key",
                table: "operation_requests",
                columns: new[] { "requested_by", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_operation_requests_to_slot_id",
                table: "operation_requests",
                column: "to_slot_id");

            migrationBuilder.CreateIndex(
                name: "IX_operation_requests_warehouse_id_box_id",
                table: "operation_requests",
                columns: new[] { "warehouse_id", "box_id" },
                unique: true,
                filter: "status IN ('PendingApproval', 'Approved', 'Applying')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "operation_requests");
        }
    }
}
