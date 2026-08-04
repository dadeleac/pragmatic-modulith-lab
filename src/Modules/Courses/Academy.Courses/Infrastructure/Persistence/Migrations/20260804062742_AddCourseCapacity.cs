using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Academy.Courses.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddCourseCapacity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "available_seats",
            schema: "courses",
            table: "courses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "capacity",
            schema: "courses",
            table: "courses",
            type: "integer",
            nullable: true);

        migrationBuilder.Sql(
            "UPDATE courses.courses SET capacity = 30, available_seats = 30;");

        migrationBuilder.AlterColumn<int>(
            name: "available_seats",
            schema: "courses",
            table: "courses",
            type: "integer",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer",
            oldNullable: true);

        migrationBuilder.AlterColumn<int>(
            name: "capacity",
            schema: "courses",
            table: "courses",
            type: "integer",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer",
            oldNullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_courses_available_seats_non_negative",
            schema: "courses",
            table: "courses",
            sql: "available_seats >= 0");

        migrationBuilder.AddCheckConstraint(
            name: "ck_courses_available_seats_within_capacity",
            schema: "courses",
            table: "courses",
            sql: "available_seats <= capacity");

        migrationBuilder.AddCheckConstraint(
            name: "ck_courses_capacity_positive",
            schema: "courses",
            table: "courses",
            sql: "capacity > 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_courses_available_seats_non_negative",
            schema: "courses",
            table: "courses");

        migrationBuilder.DropCheckConstraint(
            name: "ck_courses_available_seats_within_capacity",
            schema: "courses",
            table: "courses");

        migrationBuilder.DropCheckConstraint(
            name: "ck_courses_capacity_positive",
            schema: "courses",
            table: "courses");

        migrationBuilder.DropColumn(
            name: "available_seats",
            schema: "courses",
            table: "courses");

        migrationBuilder.DropColumn(
            name: "capacity",
            schema: "courses",
            table: "courses");
    }
}
