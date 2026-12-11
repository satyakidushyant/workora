export interface OrgChartCompany {
  /** The company's uuid (FR-AC.17). */
  id: string;
  name: string;
}

/** A person who has not left; `managerId` is null at the top of a reporting line. */
export interface OrgChartPerson {
  id: number;
  companyId: string;
  employeeCode: string;
  fullName: string;
  designation: string | null;
  departmentId: string;
  departmentName: string | null;
  branch: string | null;
  managerId: number | null;
  directReports: number;
  teamSize: number;
  level: number;
}

/** A department; `people` are its own, `headcount` includes the departments below. */
export interface OrgChartDepartment {
  /** The department's uuid. */
  id: string;
  companyId: string;
  code: string;
  name: string;
  parentId: string | null;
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
