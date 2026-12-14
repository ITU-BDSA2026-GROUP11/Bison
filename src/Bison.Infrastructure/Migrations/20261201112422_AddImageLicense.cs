using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bison.Infastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddImageLicense : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageLicense",
                table: "posts",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageLicense",
                table: "posts");
        }
    }
}
