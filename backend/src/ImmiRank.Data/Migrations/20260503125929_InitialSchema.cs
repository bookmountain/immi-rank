using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmiRank.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EoiRounds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    ReleaseDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Label = table.Column<string>(type: "text", nullable: false),
                    ScrapedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EoiRounds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Occupations",
                columns: table => new
                {
                    Code = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    SkillLevel = table.Column<int>(type: "integer", nullable: false),
                    OnMltssl = table.Column<bool>(type: "boolean", nullable: false),
                    OnStsol = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Occupations", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "InvitationRounds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    RoundId = table.Column<Guid>(type: "uuid", nullable: false),
                    VisaType = table.Column<string>(type: "text", nullable: false),
                    AnzscoCode = table.Column<string>(type: "text", nullable: false),
                    State = table.Column<string>(type: "text", nullable: true),
                    CutoffScore = table.Column<int>(type: "integer", nullable: false),
                    InvitationsIssued = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvitationRounds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvitationRounds_EoiRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "EoiRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PoolSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    RoundId = table.Column<Guid>(type: "uuid", nullable: false),
                    VisaType = table.Column<string>(type: "text", nullable: false),
                    AnzscoCode = table.Column<string>(type: "text", nullable: false),
                    State = table.Column<string>(type: "text", nullable: true),
                    ScoreBand = table.Column<int>(type: "integer", nullable: false),
                    EoiCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PoolSnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PoolSnapshots_EoiRounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "EoiRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InvitationRounds_RoundId_VisaType_AnzscoCode_State",
                table: "InvitationRounds",
                columns: new[] { "RoundId", "VisaType", "AnzscoCode", "State" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PoolSnapshots_RoundId_VisaType_AnzscoCode_ScoreBand_State",
                table: "PoolSnapshots",
                columns: new[] { "RoundId", "VisaType", "AnzscoCode", "ScoreBand", "State" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvitationRounds");

            migrationBuilder.DropTable(
                name: "Occupations");

            migrationBuilder.DropTable(
                name: "PoolSnapshots");

            migrationBuilder.DropTable(
                name: "EoiRounds");
        }
    }
}
