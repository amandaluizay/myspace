using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace myspace.database.Migrations
{
    /// <inheritdoc />
    public partial class CurrentTasksOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PersonalTasks_PersonalTasks_RescheduledTaskId",
                table: "PersonalTasks");

            migrationBuilder.DropIndex(
                name: "IX_PersonalTasks_RescheduledTaskId",
                table: "PersonalTasks");

            migrationBuilder.RenameColumn(
                name: "RescheduledTaskId",
                table: "PersonalTasks",
                newName: "ParentTaskId");

            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Exchange = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    RoutingKey = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Payload = table.Column<string>(type: "TEXT", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    StartTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true),
                    EndTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true),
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
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PersonalTasks_ParentTaskId_StartTimestamp",
                table: "PersonalTasks",
                columns: new[] { "ParentTaskId", "StartTimestamp" },
                unique: true,
                filter: "\"ParentTaskId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PersonalTasks_RescheduledId",
                table: "PersonalTasks",
                column: "RescheduledId");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_Status_NextAttemptAtUtc_CreatedTimestamp",
                table: "OutboxMessages",
                columns: new[] { "Status", "NextAttemptAtUtc", "CreatedTimestamp" });

            migrationBuilder.AddForeignKey(
                name: "FK_PersonalTasks_PersonalTasks_ParentTaskId",
                table: "PersonalTasks",
                column: "ParentTaskId",
                principalTable: "PersonalTasks",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PersonalTasks_PersonalTasks_RescheduledId",
                table: "PersonalTasks",
                column: "RescheduledId",
                principalTable: "PersonalTasks",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PersonalTasks_PersonalTasks_ParentTaskId",
                table: "PersonalTasks");

            migrationBuilder.DropForeignKey(
                name: "FK_PersonalTasks_PersonalTasks_RescheduledId",
                table: "PersonalTasks");

            migrationBuilder.DropTable(
                name: "OutboxMessages");

            migrationBuilder.DropIndex(
                name: "IX_PersonalTasks_ParentTaskId_StartTimestamp",
                table: "PersonalTasks");

            migrationBuilder.DropIndex(
                name: "IX_PersonalTasks_RescheduledId",
                table: "PersonalTasks");

            migrationBuilder.RenameColumn(
                name: "ParentTaskId",
                table: "PersonalTasks",
                newName: "RescheduledTaskId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonalTasks_RescheduledTaskId",
                table: "PersonalTasks",
                column: "RescheduledTaskId");

            migrationBuilder.AddForeignKey(
                name: "FK_PersonalTasks_PersonalTasks_RescheduledTaskId",
                table: "PersonalTasks",
                column: "RescheduledTaskId",
                principalTable: "PersonalTasks",
                principalColumn: "Id");
        }
    }
}

