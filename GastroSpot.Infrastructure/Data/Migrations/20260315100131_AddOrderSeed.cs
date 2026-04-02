using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GastroSpot.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Orders",
                columns: new[] { "Id", "CustomerEmail", "CustomerName", "CustomerPhone", "DeliveryAddress", "DeliveryTime", "OrderDate", "RestaurantId", "SpecialInstructions", "Status", "TableNumber", "TotalAmount", "Type" },
                values: new object[,]
                {
                    { 1, "jan.kowalski@example.pl", "Jan Kowalski", "+48 600 100 200", null, null, new DateTime(2024, 1, 15, 12, 0, 0, 0, DateTimeKind.Utc), 1, null, 0, 5, 88.00m, 0 },
                    { 2, "anna.nowak@example.pl", "Anna Nowak", "+48 601 200 300", null, null, new DateTime(2024, 1, 15, 14, 0, 0, 0, DateTimeKind.Utc), 2, null, 5, 0, 80.00m, 1 },
                    { 3, "piotr.wisniewski@example.pl", "Piotr Wiśniewski", "+48 602 300 400", null, null, new DateTime(2024, 1, 16, 10, 0, 0, 0, DateTimeKind.Utc), 3, null, 2, 2, 56.00m, 0 },
                    { 4, "m.kowalczyk@example.pl", "Maria Kowalczyk", null, "ul. Marszałkowska 10, Warsaw", null, new DateTime(2024, 1, 16, 18, 0, 0, 0, DateTimeKind.Utc), 1, null, 3, 0, 64.00m, 2 },
                    { 5, "t.dabrowski@example.pl", "Tomasz Dąbrowski", null, null, null, new DateTime(2024, 1, 17, 11, 0, 0, 0, DateTimeKind.Utc), 2, null, 4, 0, 84.00m, 1 }
                });

            migrationBuilder.InsertData(
                table: "OrderItems",
                columns: new[] { "Id", "MenuItemId", "Notes", "OrderId", "Quantity", "TotalPrice", "UnitPrice" },
                values: new object[,]
                {
                    { 1, 2, null, 1, 2, 56.00m, 28.00m },
                    { 2, 1, null, 1, 1, 32.00m, 32.00m },
                    { 3, 4, null, 2, 1, 42.00m, 42.00m },
                    { 4, 5, null, 2, 1, 38.00m, 38.00m },
                    { 5, 6, null, 3, 1, 34.00m, 34.00m },
                    { 6, 7, null, 3, 1, 22.00m, 22.00m },
                    { 7, 3, null, 4, 2, 36.00m, 18.00m },
                    { 8, 2, null, 4, 1, 28.00m, 28.00m },
                    { 9, 4, null, 5, 2, 84.00m, 42.00m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "OrderItems",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "OrderItems",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "OrderItems",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "OrderItems",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "OrderItems",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "OrderItems",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "OrderItems",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "OrderItems",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "OrderItems",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Orders",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Orders",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Orders",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Orders",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Orders",
                keyColumn: "Id",
                keyValue: 5);
        }
    }
}
