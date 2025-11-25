using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FirebirdAdmin.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FirebirdDatabases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DatabasePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Server = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Port = table.Column<int>(type: "integer", nullable: false),
                    Username = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EncryptedPassword = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Charset = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Dialect = table.Column<int>(type: "integer", nullable: false),
                    ConnectionTimeout = table.Column<int>(type: "integer", nullable: false),
                    PollingIntervalSeconds = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    ModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ModifiedBy = table.Column<string>(type: "text", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FirebirdDatabases", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FBAttachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AttachmentId = table.Column<long>(type: "bigint", nullable: false),
                    ServerPid = table.Column<int>(type: "integer", nullable: true),
                    State = table.Column<short>(type: "smallint", nullable: true),
                    AttachmentName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    User = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Role = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    RemoteProtocol = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    RemoteAddress = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    RemotePid = table.Column<int>(type: "integer", nullable: true),
                    CharacterSetId = table.Column<short>(type: "smallint", nullable: true),
                    Timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    GarbageCollection = table.Column<short>(type: "smallint", nullable: true),
                    RemoteProcess = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    StatId = table.Column<int>(type: "integer", nullable: true),
                    ClientVersion = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    RemoteVersion = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    RemoteHost = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    RemoteOsUser = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    AuthMethod = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    SystemFlag = table.Column<short>(type: "smallint", nullable: true),
                    IdleTimeout = table.Column<int>(type: "integer", nullable: true),
                    IdleTimer = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    StatementTimeout = table.Column<int>(type: "integer", nullable: true),
                    WireCompressed = table.Column<bool>(type: "boolean", nullable: true),
                    WireEncrypted = table.Column<bool>(type: "boolean", nullable: true),
                    WireCryptPlugin = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    SessionTimezone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ParallelWorkers = table.Column<int>(type: "integer", nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DatabaseId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FBAttachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FBAttachments_FirebirdDatabases_DatabaseId",
                        column: x => x.DatabaseId,
                        principalTable: "FirebirdDatabases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FBTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionId = table.Column<long>(type: "bigint", nullable: false),
                    AttachmentId = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<short>(type: "smallint", nullable: false),
                    Timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TopTransaction = table.Column<long>(type: "bigint", nullable: false),
                    OldestTransaction = table.Column<long>(type: "bigint", nullable: false),
                    OldestActive = table.Column<long>(type: "bigint", nullable: false),
                    IsolationMode = table.Column<short>(type: "smallint", nullable: false),
                    LockTimeout = table.Column<short>(type: "smallint", nullable: false),
                    ReadOnly = table.Column<short>(type: "smallint", nullable: false),
                    AutoCommit = table.Column<short>(type: "smallint", nullable: false),
                    AutoUndo = table.Column<short>(type: "smallint", nullable: false),
                    StatId = table.Column<int>(type: "integer", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DatabaseId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FBTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FBTransactions_FirebirdDatabases_DatabaseId",
                        column: x => x.DatabaseId,
                        principalTable: "FirebirdDatabases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FBAttachments_DatabaseId",
                table: "FBAttachments",
                column: "DatabaseId");

            migrationBuilder.CreateIndex(
                name: "IX_FBTransactions_DatabaseId",
                table: "FBTransactions",
                column: "DatabaseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FBAttachments");

            migrationBuilder.DropTable(
                name: "FBTransactions");

            migrationBuilder.DropTable(
                name: "FirebirdDatabases");
        }
    }
}
