using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace myspace.database.Migrations
{
    /// <inheritdoc />
    public partial class AddNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PersonalTaskId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ScheduledTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SentTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    Attempts = table.Column<int>(type: "INTEGER", nullable: false),
                    Error = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    CreatedTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DeletedTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_PersonalTasks_PersonalTaskId",
                        column: x => x.PersonalTaskId,
                        principalTable: "PersonalTasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_PersonalTaskId_ScheduledTimestamp",
                table: "Notifications",
                columns: new[] { "PersonalTaskId", "ScheduledTimestamp" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_Status_ScheduledTimestamp",
                table: "Notifications",
                columns: new[] { "Status", "ScheduledTimestamp" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Notifications");
        }
    }
}

