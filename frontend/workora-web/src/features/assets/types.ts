export const AssetStatus = { 1: 'Available', 2: 'Assigned', 3: 'In repair', 4: 'Retired' } as const;
export type AssetStatusCode = 1 | 2 | 3 | 4;

export interface AssetHolder {
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  since: string;
}

export interface Asset {
  id: number;
  name: string;
  assetTag: string;
  serialNumber: string | null;
  category: string;
  status: AssetStatusCode;
  purchaseCost: number | null;
  purchaseDate: string | null;
  notes: string | null;
  holder: AssetHolder | null;
  createdAt: string;
}

export interface AssetAssignment {
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  assignedDate: string;
  returnedDate: string | null;
  notes: string | null;
  returnCondition: string | null;
}

/** 1 fixed and back in stock, 2 written off when the asset was retired. */
export type AssetRepairOutcome = 1 | 2;

export interface AssetRepair {
  id: number;
  sentDate: string;
  issue: string;
  vendor: string | null;
  returnedDate: string | null;
  cost: number | null;
  outcome: AssetRepairOutcome | null;
  returnNotes: string | null;
}

export interface AssetDetail {
  asset: Asset;
  history: AssetAssignment[];
  repairs: AssetRepair[];
  repairCost: number;
}

export interface AssetRepairLogItem {
  assetId: number;
  assetTag: string;
  assetName: string;
  category: string;
  repair: AssetRepair;
}

export interface AssetRepairLog {
  items: AssetRepairLogItem[];
  openCount: number;
  totalCost: number;
}

export interface AssetRepairQuery {
  openOnly?: boolean;
  year?: number;
}

export interface SendToRepairInput {
  sentDate: string;
  issue: string;
  vendor?: string;
}

export interface RepairedInput {
  returnedDate: string;
  vendor?: string;
  cost?: number;
  notes?: string;
}

export interface AssetCounts {
  available: number;
  assigned: number;
  inRepair: number;
  retired: number;
}

export interface AssetPage {
  items: Asset[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  counts: AssetCounts;
}

export interface MyAsset {
  assignmentId: number;
  assetId: number;
  name: string;
  assetTag: string;
  serialNumber: string | null;
  category: string;
  assignedDate: string;
  returnedDate: string | null;
  notes: string | null;
  returnCondition: string | null;
}

export interface AssetQuery {
  pageNumber: number;
  pageSize: number;
  status?: AssetStatusCode;
  category?: string;
  employeeId?: number;
  searchTerm?: string;
}

export interface AssetInput {
  name: string;
  assetTag: string;
  category: string;
  serialNumber?: string | null;
  purchaseCost?: number | null;
  purchaseDate?: string | null;
  notes?: string | null;
}
