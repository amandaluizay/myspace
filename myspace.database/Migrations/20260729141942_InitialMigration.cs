using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace myspace.database.Migrations
{
    /// <inheritdoc />
    public partial class InitialMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PersonalTasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TaskType = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    Topic = table.Column<int>(type: "INTEGER", nullable: false),
                    SchedluedCron = table.Column<string>(type: "TEXT", nullable: true),
                    LimitTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true),
                    StartTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true),
                    EndTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Notes = table.Column<string>(type: "TEXT", nullable: true),
                    RescheduledId = table.Column<Guid>(type: "TEXT", nullable: true),
                    RescheduledTaskId = table.Column<Guid>(type: "TEXT", nullable: true),
                    ClosedTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ClosedReason = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DeletedTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonalTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonalTasks_PersonalTasks_RescheduledTaskId",
                        column: x => x.RescheduledTaskId,
                        principalTable: "PersonalTasks",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_PersonalTasks_RescheduledTaskId",
                table: "PersonalTasks",
                column: "RescheduledTaskId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PersonalTasks");
        }
    }
}
