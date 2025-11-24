using System;

namespace FirebirdAdmin.Application.Models
{
    public abstract class BaseEntity
    {
        public Guid Id { get; init; }
    
        // Creation Audit
        public DateTime CreatedAt { get; init; }
        public string CreatedBy { get; init; } = string.Empty;

        // Modification Audit
        public DateTime ModifiedAt { get; init; }
        public string ModifiedBy { get; init; } = string.Empty;

        // Soft Delete Audit (Optional but recommended for full history)
        public bool IsDeleted { get; init; }
        public DateTime? DeletedAt { get; init; }
        public string DeletedBy { get; init; } = string.Empty;
    
        // Concurrency Control (Optional)
        // Helps prevent overwriting changes if two users edit the same record
        public byte[] RowVersion { get; init; } = [];
    }
}
