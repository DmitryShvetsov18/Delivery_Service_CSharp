using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeliveryService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDeliveriesToday : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_users_courier",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_deliveries",
                table: "users");

            migrationBuilder.DropColumn(
                name: "deliveries_today",
                table: "users");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_courier",
                table: "users",
                sql: "role <> 'courier' OR (first_name IS NOT NULL AND last_name IS NOT NULL AND contact_phone IS NOT NULL AND status IS NOT NULL AND body_length_cm IS NOT NULL AND body_width_cm IS NOT NULL AND body_height_cm IS NOT NULL AND carrying_capacity_kg IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_users_courier",
                table: "users");

            migrationBuilder.AddColumn<int>(
                name: "deliveries_today",
                table: "users",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("UPDATE users SET deliveries_today = 0 WHERE role = 'courier'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_courier",
                table: "users",
                sql: "role <> 'courier' OR (first_name IS NOT NULL AND last_name IS NOT NULL AND contact_phone IS NOT NULL AND status IS NOT NULL AND body_length_cm IS NOT NULL AND body_width_cm IS NOT NULL AND body_height_cm IS NOT NULL AND carrying_capacity_kg IS NOT NULL AND deliveries_today IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_deliveries",
                table: "users",
                sql: "deliveries_today >= 0");
        }
    }
}
