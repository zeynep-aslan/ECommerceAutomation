using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CatalogService.Migrations
{
    /// <inheritdoc />
    public partial class FixSeedDeterministic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: new Guid("0405f0c3-95c5-4995-83aa-0d548899366a"));

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: new Guid("47723d1e-d16f-4fc7-b954-61f4099e75e3"));

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: new Guid("b4ea35d3-b1a4-43ae-af58-e38161301232"));

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "Category", "CreatedAt", "Description", "ImageUrl", "Name", "Price", "StockQuantity", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111111"), "Electronics", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "High performance laptop", "https://m.media-amazon.com/images/I/4171laohpsL._AC_SR290,290_.jpg", "Laptop", 999.99m, 50, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("22222222-2222-2222-2222-222222222222"), "Electronics", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Latest model smartphone", "https://cdn.cimri.io/image/1200x1200/apple-iphone-16-pro-max-256gb-col-titanyum_917055484.jpg", "Smartphone", 699.99m, 100, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("33333333-3333-3333-3333-333333333333"), "Electronics", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Wireless noise-canceling headphones", "https://www.sony.com.tr/image/5d02da5df552836db894cead8a68f5f3?fmt=pjpeg&resMode=bisharp&wid=360", "Headphones", 199.99m, 75, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111111"));

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222222"));

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333333"));

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "Category", "CreatedAt", "Description", "ImageUrl", "Name", "Price", "StockQuantity", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("0405f0c3-95c5-4995-83aa-0d548899366a"), "Electronics", new DateTime(2026, 1, 18, 11, 19, 3, 341, DateTimeKind.Utc).AddTicks(9116), "Latest model smartphone", "https://cdn.cimri.io/image/1200x1200/apple-iphone-16-pro-max-256gb-col-titanyum_917055484.jpg", "Smartphone", 699.99m, 100, new DateTime(2026, 1, 18, 11, 19, 3, 341, DateTimeKind.Utc).AddTicks(9116) },
                    { new Guid("47723d1e-d16f-4fc7-b954-61f4099e75e3"), "Electronics", new DateTime(2026, 1, 18, 11, 19, 3, 341, DateTimeKind.Utc).AddTicks(8980), "High performance laptop", "https://m.media-amazon.com/images/I/4171laohpsL._AC_SR290,290_.jpg", "Laptop", 999.99m, 50, new DateTime(2026, 1, 18, 11, 19, 3, 341, DateTimeKind.Utc).AddTicks(9056) },
                    { new Guid("b4ea35d3-b1a4-43ae-af58-e38161301232"), "Electronics", new DateTime(2026, 1, 18, 11, 19, 3, 341, DateTimeKind.Utc).AddTicks(9118), "Wireless noise-canceling headphones", "https://www.sony.com.tr/image/5d02da5df552836db894cead8a68f5f3?fmt=pjpeg&resMode=bisharp&wid=360", "Headphones", 199.99m, 75, new DateTime(2026, 1, 18, 11, 19, 3, 341, DateTimeKind.Utc).AddTicks(9118) }
                });
        }
    }
}
