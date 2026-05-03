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
                name: "eoi_rounds",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    release_date = table.Column<DateOnly>(type: "date", nullable: false),
                    label = table.Column<string>(type: "text", nullable: false),
                    scraped_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_eoi_rounds", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "occupations",
                columns: table => new
                {
                    code = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    skill_level = table.Column<int>(type: "integer", nullable: false),
                    on_mltssl = table.Column<bool>(type: "boolean", nullable: false),
                    on_stsol = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_occupations", x => x.code);
                });

            migrationBuilder.CreateTable(
                name: "invitation_rounds",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    round_id = table.Column<Guid>(type: "uuid", nullable: false),
                    visa_type = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    anzsco_code = table.Column<string>(type: "text", nullable: false),
                    state = table.Column<string>(type: "text", nullable: true),
                    cutoff_score = table.Column<int>(type: "integer", nullable: false),
                    invitations_issued = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invitation_rounds", x => x.id);
                    table.ForeignKey(
                        name: "fk_invitation_rounds_eoi_rounds_round_id",
                        column: x => x.round_id,
                        principalTable: "eoi_rounds",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pool_snapshots",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    round_id = table.Column<Guid>(type: "uuid", nullable: false),
                    visa_type = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    anzsco_code = table.Column<string>(type: "text", nullable: false),
                    state = table.Column<string>(type: "text", nullable: true),
                    score_band = table.Column<int>(type: "integer", nullable: false),
                    eoi_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pool_snapshots", x => x.id);
                    table.ForeignKey(
                        name: "fk_pool_snapshots_eoi_rounds_round_id",
                        column: x => x.round_id,
                        principalTable: "eoi_rounds",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_eoi_rounds_release_date",
                table: "eoi_rounds",
                column: "release_date",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_invitation_rounds_round_id_visa_type_anzsco_code_state",
                table: "invitation_rounds",
                columns: new[] { "round_id", "visa_type", "anzsco_code", "state" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pool_snapshots_round_id_visa_type_anzsco_code_score_band_st",
                table: "pool_snapshots",
                columns: new[] { "round_id", "visa_type", "anzsco_code", "score_band", "state" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "invitation_rounds");

            migrationBuilder.DropTable(
                name: "occupations");

            migrationBuilder.DropTable(
                name: "pool_snapshots");

            migrationBuilder.DropTable(
                name: "eoi_rounds");
        }
    }
}
