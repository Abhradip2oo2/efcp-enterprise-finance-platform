namespace EFCP.Contracts.Events.Identity;

public sealed record UserCreatedV1(
    Guid UserId,
    Guid TenantId,
    string Email,
    string FullName,
    Guid? DepartmentId,
    IReadOnlyCollection<string> Roles);
