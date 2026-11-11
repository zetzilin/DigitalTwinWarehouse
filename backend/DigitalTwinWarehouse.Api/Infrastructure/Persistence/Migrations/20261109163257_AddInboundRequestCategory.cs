using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInboundRequestCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "category",
                table: "operation_requests",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "category",
                table: "operation_requests");
        }
    }
}
