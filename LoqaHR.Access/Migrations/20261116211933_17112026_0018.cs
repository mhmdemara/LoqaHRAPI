using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class _17112026_0018 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Dob",
                table: "AspNetUsers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "Dob",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);
        }
    }
}
