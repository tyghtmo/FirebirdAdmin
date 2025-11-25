using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FirebirdAdmin.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFBAttachmentsTransactionsRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_FBAttachments_DatabaseId_RecordedAt_AttachmentId",
                table: "FBAttachments",
                columns: new[] { "DatabaseId", "RecordedAt", "AttachmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_FBTransactions_DatabaseId_RecordedAt_AttachmentId",
                table: "FBTransactions",
                columns: new[] { "DatabaseId", "RecordedAt", "AttachmentId" });

            migrationBuilder.AddForeignKey(
                name: "FK_FBTransactions_FBAttachments_DatabaseId_RecordedAt_Attachme~",
                table: "FBTransactions",
                columns: new[] { "DatabaseId", "RecordedAt", "AttachmentId" },
                principalTable: "FBAttachments",
                principalColumns: new[] { "DatabaseId", "RecordedAt", "AttachmentId" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FBTransactions_FBAttachments_DatabaseId_RecordedAt_Attachme~",
                table: "FBTransactions");

            migrationBuilder.DropIndex(
                name: "IX_FBTransactions_DatabaseId_RecordedAt_AttachmentId",
                table: "FBTransactions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_FBAttachments_DatabaseId_RecordedAt_AttachmentId",
                table: "FBAttachments");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_FBAttachments_DatabaseId_AttachmentId",
                table: "FBAttachments",
                columns: new[] { "DatabaseId", "AttachmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_FBTransactions_DatabaseId_AttachmentId",
                table: "FBTransactions",
                columns: new[] { "DatabaseId", "AttachmentId" });

            migrationBuilder.AddForeignKey(
                name: "FK_FBTransactions_FBAttachments_DatabaseId_AttachmentId",
                table: "FBTransactions",
                columns: new[] { "DatabaseId", "AttachmentId" },
                principalTable: "FBAttachments",
                principalColumns: new[] { "DatabaseId", "AttachmentId" },
                onDelete: ReferentialAction.Cascade);
        }
    }
}
