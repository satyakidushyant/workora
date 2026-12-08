namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for role.</summary>
public static class RoleMessages
{
    public const string Created = "Role created successfully.";
    public const string Updated = "Role updated successfully.";
    public const string Deleted = "Role deleted successfully.";
    public const string NotFound = "Role not found.";
    public const string SystemRoleImmutable = "Cannot modify or delete a system-defined role.";
    public const string PermissionsUpdated = "Role permissions updated successfully.";
    public const string NameAlreadyExists = "A role with this name already exists.";
    public const string InUseCannotBeDeleted = "Role cannot be deleted because it is currently assigned to one or more users.";
    public const string UsedByPayrollApproval = "Role cannot be deleted because a payroll approval level uses it. Choose another role for that level first.";
    public const string ValidSourceRoleIDIsRequired = "Valid source role ID is required.";
    public const string NewRoleNameIsRequired = "New role name is required.";
    public const string RoleNameMustNotExceed100 = "Role name must not exceed 100 characters.";
    public const string DescriptionMustNotExceed500Characters = "Description must not exceed 500 characters.";
    public const string RoleNameIsRequired = "Role name is required.";
    public const string ValidIdIsRequired = "Valid Id is required.";
    public const string ValidRoleIDIsRequired = "Valid role ID is required.";
    public const string PermissionIDsListMustNotBe = "Permission IDs list must not be null.";
}
