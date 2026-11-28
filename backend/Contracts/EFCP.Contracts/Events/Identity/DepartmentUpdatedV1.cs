namespace EFCP.Contracts.Events.Identity;

public sealed record DepartmentUpdatedV1(
    Guid DepartmentId,
    Guid TenantId,
    string Name,
    string Code,
    Guid? ManagerUserId,
    bool IsActive);
