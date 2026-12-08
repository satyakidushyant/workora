export interface OrgChartCompany {
  id: number;
  name: string;
}

/** A person who has not left; `managerId` is null at the top of a reporting line. */
export interface OrgChartPerson {
  id: number;
  companyId: number;
  employeeCode: string;
  fullName: string;
  designation: string | null;
  departmentId: number;
  departmentName: string | null;
  branch: string | null;
  managerId: number | null;
  directReports: number;
  teamSize: number;
  level: number;
}

/** A department; `people` are its own, `headcount` includes the departments below. */
export interface OrgChartDepartment {
  id: number;
  companyId: number;
  code: string;
  name: string;
  parentId: number | null;
  headEmployeeId: number | null;
  headName: string | null;
  people: number;
  headcount: number;
  level: number;
}

export interface OrgChart {
  allCompanies: boolean;
  canSeeAllCompanies: boolean;
  companies: OrgChartCompany[];
  people: OrgChartPerson[];
  departments: OrgChartDepartment[];
}
