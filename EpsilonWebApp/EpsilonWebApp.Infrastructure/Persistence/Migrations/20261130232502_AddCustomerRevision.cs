using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EpsilonWebApp.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerRevision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "Revision",
                table: "Customers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql("EXEC(N'UPDATE [Customers] SET [Revision] = NEWID() WHERE [Revision] IS NULL');");

            migrationBuilder.AlterColumn<Guid>(
                name: "Revision",
                table: "Customers",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Revision",
                table: "Customers");
        }
    }
}
