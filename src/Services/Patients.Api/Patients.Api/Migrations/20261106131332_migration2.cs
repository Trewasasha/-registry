using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Patients.Api.Migrations
{
    /// <inheritdoc />
    public partial class migration2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DateOfBirth",
                table: "patients",
                newName: "BirthDate");

            migrationBuilder.RenameIndex(
                name: "IX_patients_FirstName_LastName_MiddleName_DateOfBirth",
                table: "patients",
                newName: "IX_patients_FirstName_LastName_MiddleName_BirthDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "BirthDate",
                table: "patients",
                newName: "DateOfBirth");

            migrationBuilder.RenameIndex(
                name: "IX_patients_FirstName_LastName_MiddleName_BirthDate",
                table: "patients",
                newName: "IX_patients_FirstName_LastName_MiddleName_DateOfBirth");
        }
    }
}
