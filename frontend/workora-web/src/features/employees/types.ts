export const EmploymentStatus = { 1: 'Active', 2: 'Probation', 3: 'On leave', 4: 'Resigned', 5: 'Terminated' } as const;
export const EmploymentType = { 1: 'Full-time', 2: 'Part-time', 3: 'Contract', 4: 'Intern' } as const;
export const Gender = { 1: 'Male', 2: 'Female', 3: 'Other', 4: 'Prefer not to say' } as const;
export const MaritalStatus = { 1: 'Single', 2: 'Married', 3: 'Divorced', 4: 'Widowed' } as const;

export interface Employee {
  /** The uuid (FR-AC.17); an employee has no other id outside the API. */
  id: string;
  /** Row version; sent back on save so a save over someone else's change is refused. */
  version: number;
  employeeCode: string;
  firstName: string;
  lastName: string;
  fullName: string;
  email: string;
  phone: string | null;
  dateOfBirth: string;
  gender: keyof typeof Gender;
  maritalStatus: keyof typeof MaritalStatus;
  hireDate: string;
  departmentId: string;
  departmentName: string | null;
  designationId: string;
  designationTitle: string | null;
  branchId: string;
  branchName: string | null;
  managerId: string | null;
  managerName: string | null;
  employmentStatus: keyof typeof EmploymentStatus;
  employmentType: keyof typeof EmploymentType;
  terminationDate: string | null;
  isActive: boolean;
  /** The linked login, if the employee has one. */
  userId: string | null;
  createdAt: string;
}

export interface EmergencyContact {
  id: string;
  name: string;
  relationship: string;
  phoneNumber: string;
  alternativePhoneNumber: string | null;
  isPrimary: boolean;
}

export interface BankDetail {
  id: string;
  bankName: string;
  accountNumber: string;
  accountHolderName: string;
  branchCode: string | null;
  swiftCode: string | null;
  isPrimary: boolean;
}

export interface EmploymentHistory {
  id: string;
  effectiveDate: string;
  eventType: string;
  previousDepartmentId: string | null;
  newDepartmentId: string | null;
  previousDesignationId: string | null;
  newDesignationId: string | null;
  previousBranchId: string | null;
  newBranchId: string | null;
  notes: string | null;
}

export interface EmployeeDetail extends Employee {
  address: string | null;
  terminationReason: string | null;
  pan: string | null;
  uan: string | null;
  esicNumber: string | null;
  emergencyContacts: EmergencyContact[];
  bankDetails: BankDetail[];
  employmentHistory: EmploymentHistory[];
}

export interface Lookup {
  /** The uuid of the department, designation or branch (FR-AC.17). */
  id: string;
  name: string;
  departmentId?: string;
}

export interface EmployeeQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  departmentId?: string;
  branchId?: string;
  status?: number;
}

export interface UpdateEmployeeInput {
  /** The version that was loaded; a newer one on the server refuses the save. */
  version?: number;
  firstName: string;
  lastName: string;
  phone?: string | null;
  dateOfBirth: string;
  gender: number;
  maritalStatus: number;
  managerId: string | null;
  address?: string | null;
}

/** Transfer and rehire take the same placement. */
export interface PlacementInput {
  departmentId: string;
  designationId: string;
  branchId: string;
  managerId: string | null;
  notes?: string | null;
}

export interface EmergencyContactInput {
  id?: string | null;
  name: string;
  relationship: string;
  phoneNumber: string;
  alternativePhoneNumber?: string | null;
  isPrimary: boolean;
}

export interface BankDetailInput {
  id?: string | null;
  bankName: string;
  accountNumber: string;
  accountHolderName: string;
  branchCode?: string | null;
  swiftCode?: string | null;
  isPrimary: boolean;
  /** The signed-in user's own password, re-entered to confirm the change (NFR-SEC.6). */
  currentPassword: string;
}

export interface CreateEmployeeInput {
  firstName: string;
  lastName: string;
  email: string;
  phone?: string;
  nationalId: string;
  dateOfBirth: string;
  gender: number;
  maritalStatus: number;
  hireDate: string;
  departmentId: string;
  designationId: string;
  branchId: string;
  managerId?: string | null;
  employmentType: number;
  address?: string;
}
