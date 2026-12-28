export interface SupportCompany {
  /** The company's uuid (FR-AC.17). */
  id: string;
  name: string;
  code: string;
  currency: string;
  isActive: boolean;
}

export interface SupportEmployee {
  /** The uuid. */
  id: string;
  employeeCode: string;
  fullName: string;
  email: string;
  departmentName: string | null;
  designationTitle: string | null;
  branchName: string | null;
  employmentStatus: number;
  hireDate: string;
  isActive: boolean;
}

export interface SupportUser {
  /** The uuid. */
  id: string;
  email: string;
  fullName: string;
  companyName: string | null;
  roles: string[];
  isActive: boolean;
  isLockedOut: boolean;
}

export interface SupportDepartment { id: string; code: string; name: string; companyName: string | null; parentDepartmentName: string | null; designationsCount: number; isActive: boolean }
export interface SupportDesignation { id: string; title: string; departmentName: string | null; level: number; grade: string | null; isActive: boolean }
export interface SupportBranch { id: string; code: string; name: string; location: string; timezone: string; isHeadOffice: boolean; isActive: boolean }
export interface SupportLeaveRequest {
  uuid: string; employeeName: string | null; employeeCode: string | null; leaveTypeName: string | null;
  startDate: string; endDate: string; daysCount: number; status: number;
}
export interface SupportPayrollRun {
  uuid: string; periodMonth: number; periodYear: number; status: number; runType: number; totalEmployees: number; totalNetPay: number;
}

export interface PageQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
}
