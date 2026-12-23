using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Pgvector;

#nullable disable

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialHybridSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "hybrid_search");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.CreateTable(
                name: "collection",
                schema: "hybrid_search",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    corpus_sha256 = table.Column<string>(type: "text", nullable: false),
                    expected_count = table.Column<int>(type: "integer", nullable: false),
                    model_tag = table.Column<string>(type: "text", nullable: false),
                    model_digest = table.Column<string>(type: "text", nullable: false),
                    embedding_profile = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_collection", x => x.id);
                    table.CheckConstraint("ck_collection_single_row", "id = 1");
                });

            migrationBuilder.CreateTable(
                name: "passages",
                schema: "hybrid_search",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    source_id = table.Column<string>(type: "text", nullable: false),
                    article_id = table.Column<string>(type: "text", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    source_url = table.Column<string>(type: "text", nullable: false),
                    language = table.Column<string>(type: "text", nullable: false),
                    theme = table.Column<string>(type: "text", nullable: false),
                    paragraph_index = table.Column<int>(type: "integer", nullable: false),
                    dataset_source = table.Column<string>(type: "text", nullable: false),
                    dataset_snapshot = table.Column<string>(type: "text", nullable: false),
                    dataset_revision = table.Column<string>(type: "text", nullable: false),
                    corpus_sha256 = table.Column<string>(type: "text", nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    embedding = table.Column<Vector>(type: "vector(768)", nullable: false),
                    model_tag = table.Column<string>(type: "text", nullable: false),
                    model_digest = table.Column<string>(type: "text", nullable: false),
                    embedding_profile = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_passages", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_passages_source_id",
                schema: "hybrid_search",
                table: "passages",
                column: "source_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "collection",
                schema: "hybrid_search");

            migrationBuilder.DropTable(
                name: "passages",
                schema: "hybrid_search");
        }
    }
}
