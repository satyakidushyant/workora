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

export interface AssetDetail {
  asset: Asset;
  history: AssetAssignment[];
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
