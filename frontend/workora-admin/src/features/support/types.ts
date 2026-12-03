export interface SupportCompany {
  uuid: string;
  name: string;
  code: string;
  currency: string;
  isActive: boolean;
}

export interface SupportEmployee {
  uuid: string;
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
  uuid: string;
  email: string;
  fullName: string;
  companyName: string | null;
  roles: string[];
  isActive: boolean;
}

export interface PageQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
}
