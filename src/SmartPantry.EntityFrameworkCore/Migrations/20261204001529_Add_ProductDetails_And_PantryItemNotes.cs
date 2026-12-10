using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPantry.Migrations
{
    /// <inheritdoc />
    public partial class Add_ProductDetails_And_PantryItemNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Allergens",
                table: "AppProducts",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Categories",
                table: "AppProducts",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "AppProducts",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IngredientsText",
                table: "AppProducts",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NovaGroup",
                table: "AppProducts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NutriScore",
                table: "AppProducts",
                type: "nvarchar(1)",
                maxLength: 1,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "AppPantryItems",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            // RN-04: antes de crear el índice único se unifican los productos que ya estuvieran
            // duplicados por código de barras (los ítems de despensa pasan al producto conservado).
            migrationBuilder.Sql(@"
WITH ranked AS (
    SELECT Id, Barcode, ROW_NUMBER() OVER (PARTITION BY Barcode ORDER BY Id) AS rn FROM AppProducts
), dup AS (
    SELECT d.Id AS DupId, k.Id AS KeepId
    FROM ranked d JOIN ranked k ON k.Barcode = d.Barcode AND k.rn = 1
    WHERE d.rn > 1
)
UPDATE pi SET pi.ProductId = dup.KeepId
FROM AppPantryItems pi JOIN dup ON pi.ProductId = dup.DupId;");

            migrationBuilder.Sql(@"
WITH ranked AS (
    SELECT Id, ROW_NUMBER() OVER (PARTITION BY Barcode ORDER BY Id) AS rn FROM AppProducts
)
DELETE FROM AppProducts WHERE Id IN (SELECT Id FROM ranked WHERE rn > 1);");

            migrationBuilder.CreateIndex(
                name: "IX_AppProducts_Barcode",
                table: "AppProducts",
                column: "Barcode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AppProducts_Barcode",
                table: "AppProducts");

            migrationBuilder.DropColumn(
                name: "Allergens",
                table: "AppProducts");

            migrationBuilder.DropColumn(
                name: "Categories",
                table: "AppProducts");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "AppProducts");

            migrationBuilder.DropColumn(
                name: "IngredientsText",
                table: "AppProducts");

            migrationBuilder.DropColumn(
                name: "NovaGroup",
                table: "AppProducts");

            migrationBuilder.DropColumn(
                name: "NutriScore",
                table: "AppProducts");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "AppPantryItems");
        }
    }
}
