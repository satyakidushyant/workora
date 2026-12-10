import { Roles } from '@workora/shared/constants/permissions';

/** The owner role: only an owner (or platform support) may give it or take it away. */
export const OwnerRole = Roles.TenantAdmin;

/** True when the signed-in user may give or take away the owner role. */
export function canChangeOwnerRole(myRoles: readonly string[] | undefined): boolean {
  return !!myRoles && (myRoles.includes(Roles.TenantAdmin) || myRoles.includes(Roles.SuperAdmin));
}
