export interface User {
  /** The uuid of the login (FR-AC.17). */
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  fullName: string;
  employeeId: string | null;
  employeeCode: string | null;
  departmentName: string | null;
  companyName: string | null;
  isActive: boolean;
  createdAt: string;
  roles: string[];
}

export interface UserDetail extends User {
  failedLoginAttempts: number;
  lockoutEnd: string | null;
  isLockedOut: boolean;
}

export interface UserCompanyAccess {
  companyUuid: string;
  code: string;
  name: string;
  isDefault: boolean;
}

export interface UserQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  isActive?: boolean;
}

export interface CreateUserInput {
  email: string;
  firstName: string;
  lastName: string;
  password: string;
  roleId?: string;
  /** Links the login to this employee record. */
  employeeId?: string;
}
