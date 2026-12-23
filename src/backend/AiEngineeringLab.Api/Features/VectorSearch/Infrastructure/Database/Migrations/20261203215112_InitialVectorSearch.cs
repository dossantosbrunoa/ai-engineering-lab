using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Pgvector;

#nullable disable

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialVectorSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.CreateTable(
                name: "vector_index_builds",
                columns: table => new
                {
                    method = table.Column<string>(type: "text", nullable: false),
                    lists = table.Column<int>(type: "integer", nullable: true),
                    m = table.Column<int>(type: "integer", nullable: true),
                    ef_construction = table.Column<int>(type: "integer", nullable: true),
                    record_count = table.Column<int>(type: "integer", nullable: false),
                    build_milliseconds = table.Column<double>(type: "double precision", nullable: false),
                    built_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vector_index_builds", x => x.method);
                    table.CheckConstraint("ck_vector_index_builds_method", "method IN ('hnsw', 'ivfflat')");
                });

            migrationBuilder.CreateTable(
                name: "vector_records",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    kind = table.Column<string>(type: "text", nullable: false),
                    source_id = table.Column<string>(type: "text", nullable: true),
                    article_id = table.Column<string>(type: "text", nullable: true),
                    title = table.Column<string>(type: "text", nullable: true),
                    source_url = table.Column<string>(type: "text", nullable: true),
                    language = table.Column<string>(type: "text", nullable: true),
                    dataset_source = table.Column<string>(type: "text", nullable: true),
                    dataset_snapshot = table.Column<string>(type: "text", nullable: true),
                    dataset_revision = table.Column<string>(type: "text", nullable: true),
                    corpus_sha256 = table.Column<string>(type: "text", nullable: true),
                    content = table.Column<string>(type: "text", nullable: false),
                    embedding_hnsw = table.Column<Vector>(type: "vector(768)", nullable: false),
                    embedding_ivfflat = table.Column<Vector>(type: "vector(768)", nullable: false),
                    model_tag = table.Column<string>(type: "text", nullable: false),
                    model_digest = table.Column<string>(type: "text", nullable: false),
                    embedding_profile = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vector_records", x => x.id);
                    table.CheckConstraint("ck_vector_records_kind", "kind IN ('seed', 'user')");
                    table.CheckConstraint("ck_vector_records_same_embedding", "embedding_hnsw = embedding_ivfflat");
                });

            migrationBuilder.CreateIndex(
                name: "ux_vector_records_source_id",
                table: "vector_records",
                column: "source_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "vector_index_builds");

            migrationBuilder.DropTable(
                name: "vector_records");
        }
    }
}
