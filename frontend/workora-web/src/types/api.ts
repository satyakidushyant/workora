/** Mirrors Workora.Shared.Responses.ApiResponse<T>. */
export interface ApiResponse<T> {
  isSuccess: boolean;
  data: T | null;
  message?: string | null;
  errors?: FieldError[] | null;
  correlationId?: string | null;
  errorCode?: string | null;
}

export interface FieldError {
  field: string;
  message: string;
}

/** Mirrors Workora.Shared.Responses.PagedResponse<T>. */
export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export interface PageQuery {
  pageNumber?: number;
  pageSize?: number;
}
