/** Tenancy error codes returned in ApiResponse.errorCode (MultiTenancy_Architecture.md §13). */
export const ErrorCodes = {
  TenantNotFound: 'TENANT_NOT_FOUND',
  TenantSuspended: 'TENANT_SUSPENDED',
  TenantCancelled: 'TENANT_CANCELLED',
  CompanyAccessDenied: 'COMPANY_ACCESS_DENIED',
  SupportModeReadOnly: 'SUPPORT_MODE_READ_ONLY',
  TenantContextMissing: 'TENANT_CONTEXT_MISSING',
  SessionUpgradeRequired: 'SESSION_UPGRADE_REQUIRED',
  SessionRevoked: 'SESSION_REVOKED',
  SubscriptionExpired: 'SUBSCRIPTION_EXPIRED',
  ModuleNotLicensed: 'MODULE_NOT_LICENSED',
  PlanSeatCapExceeded: 'PLAN_SEAT_CAP_EXCEEDED',
  PlanCompanyCapExceeded: 'PLAN_COMPANY_CAP_EXCEEDED',
  SensitiveDataRestricted: 'SENSITIVE_DATA_RESTRICTED',
  LastTenantAdmin: 'LAST_TENANT_ADMIN',
  RoleNotEditable: 'ROLE_NOT_EDITABLE',
  PermissionNotAssignable: 'PERMISSION_NOT_ASSIGNABLE',
} as const;
