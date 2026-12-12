namespace BookNPlay.Domain.Entities.Handlers;

public sealed class HandlerAssignmentPermission
{
    public long HandlerAssignmentId { get; set; }
    public int PermissionId { get; set; }
    public Guid GrantedBy { get; set; }
    public DateTimeOffset GrantedAt { get; set; }
}