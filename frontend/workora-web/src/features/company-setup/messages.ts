import { ApiError } from '@workora/shared/lib/api-error';

/** Server message for a failed write; a refused delete usually means the record is still in use. */
export function setupErrorMessage(error: unknown, action: 'save' | 'delete' = 'save'): string {
  const e = ApiError.from(error);
  if (action === 'delete' && (e.status === 409 || e.status >= 500)) {
    return 'It is still in use (by employees, designations or sub-departments). Move those first.';
  }
  return e.message;
}

/** User-facing company setup messages: toasts and form validation. */
export const CompanySetupMessages = {
  LettersDigitsAndOnly: 'Letters, digits, - and _ only',
  Required: 'Required',
  ChooseDepartment: 'Choose a department',
  AtLeast1: 'At least 1',
  WholeNumber: 'Whole number',
  EnterLevel: 'Enter a level',
  ChooseTimeZone: 'Choose a time zone',
  LatitudeRange: 'Latitude is from -90 to 90',
  LongitudeRange: 'Longitude is from -180 to 180',
  BothCoordinates: 'Enter both latitude and longitude, or neither',
  RadiusRange: 'A whole number of metres from 25 to 5000',
  RadiusNeedsPlace: 'Set the latitude and longitude first',
  PlaceTaken: 'Place set from your location',
  PlaceFromHere: 'Use my current location',
  BranchUpdated: 'Branch updated',
  BranchAdded: 'Branch added',
  CouldNotDeleteBranch: 'Could not delete the branch',
  BranchDeleted: 'Branch deleted',
  DepartmentUpdated: 'Department updated',
  DepartmentAdded: 'Department added',
  CouldNotDeleteDepartment: 'Could not delete the department',
  DepartmentDeleted: 'Department deleted',
  DesignationUpdated: 'Designation updated',
  DesignationAdded: 'Designation added',
  CouldNotDeleteDesignation: 'Could not delete the designation',
  DesignationDeleted: 'Designation deleted',
} as const;
