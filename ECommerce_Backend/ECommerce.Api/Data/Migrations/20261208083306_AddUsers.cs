using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "UserId", "Name", "Email", "PasswordHash", "Role", "IsActive" },
                values: new object[]
                {
                    1,
                    "Sample Admin",
                    "admin@ecommerce.local",
                    "AQAAAAEAACcQAAAAEP0hw/bqUWoPA5U3R/nXqEn0eNh0Rh1qFe3pDG/TAFlNWnJx1RVMCi2x8SmnQqlVUA==",
                    "Admin",
                    true
                });
            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "UserId", "Name", "Email", "PasswordHash", "Role", "IsActive" },
                values: new object[]
                {
                    2,
                    "Sample Customer",
                    "customer@ecommerce.local",
                    "AQAAAAEAACcQAAAAEHqfQqGPHI7eAmehwlQJzYMda8ceIhujHFoeXynGl7nV7K0bawr2ZWe43pDUQrIr6A==",
                    "Customer",
                    true
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
