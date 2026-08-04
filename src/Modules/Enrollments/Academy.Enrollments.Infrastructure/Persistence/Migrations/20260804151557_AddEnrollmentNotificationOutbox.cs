using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
#pragma warning disable CA1861 // Generated EF migration uses a constant composite-index array.

namespace Academy.Enrollments.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddEnrollmentNotificationOutbox : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "enrollment_notification_outbox",
            schema: "enrollments",
            columns: table => new
            {
                message_id = table.Column<Guid>(type: "uuid", nullable: false),
                enrollment_id = table.Column<Guid>(type: "uuid", nullable: false),
                learner_id = table.Column<Guid>(type: "uuid", nullable: false),
                course_id = table.Column<Guid>(type: "uuid", nullable: false),
                enrolled_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                attempt_count = table.Column<int>(type: "integer", nullable: false),
                next_attempt_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                processed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                last_error = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_enrollment_notification_outbox", x => x.message_id);
                table.CheckConstraint("ck_enrollment_notification_outbox_attempt_count", "attempt_count >= 0");
                table.UniqueConstraint("uq_enrollment_notification_outbox_enrollment_id", x => x.enrollment_id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_enrollment_notification_outbox_pending",
            schema: "enrollments",
            table: "enrollment_notification_outbox",
            columns: new[] { "processed_at_utc", "next_attempt_at_utc" });

    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "enrollment_notification_outbox",
            schema: "enrollments");
    }
}
#pragma warning restore CA1861
