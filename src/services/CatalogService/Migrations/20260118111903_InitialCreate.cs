using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CatalogService.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ImageUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StockQuantity = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                });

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Products");
        }
    }
}
