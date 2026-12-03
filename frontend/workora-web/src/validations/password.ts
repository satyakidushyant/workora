import { z } from 'zod';

/** Password rule shared by sign-up, reset and admin-set passwords. */
export const passwordRule = z
  .string()
  .min(8, 'At least 8 characters')
  .regex(/[A-Z]/, 'Add an upper-case letter')
  .regex(/[a-z]/, 'Add a lower-case letter')
  .regex(/\d/, 'Add a digit');
