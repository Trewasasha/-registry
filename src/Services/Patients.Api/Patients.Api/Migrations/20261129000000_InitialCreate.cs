using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Patients.Api.Data;

#nullable disable

namespace Patients.Api.Migrations
{
    /// <summary>Начальная схема patient_db — таблица patient по описанию БД (лаб. №2, раздел 5).</summary>
    [DbContext(typeof(PatientsDbContext))]
    [Migration("20261129000000_InitialCreate")]
    public partial class InitialCreate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "patient",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    last_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    first_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    middle_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    birth_date = table.Column<DateOnly>(type: "date", nullable: false),
                    phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    policy_number = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_patient", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_patient_fio",
                table: "patient",
                columns: new[] { "last_name", "first_name", "birth_date" });

            migrationBuilder.CreateIndex(
                name: "ux_patient_policy",
                table: "patient",
                column: "policy_number",
                unique: true,
                filter: "policy_number IS NOT NULL AND NOT is_deleted");

            migrationBuilder.CreateIndex(
                name: "ux_patient_fio_no_policy",
                table: "patient",
                columns: new[] { "last_name", "first_name", "middle_name", "birth_date" },
                unique: true,
                filter: "policy_number IS NULL AND NOT is_deleted")
                .Annotation("Npgsql:NullsDistinct", false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "patient");
        }
    }
}
