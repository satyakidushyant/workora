import { z } from 'zod';
import { AuthMessages } from '../constants/messages';

/** Password rule shared by sign-up, reset and admin-set passwords. */
export const passwordRule = z
  .string()
  .min(8, AuthMessages.AtLeast8Characters)
  .regex(/[A-Z]/, AuthMessages.AddUpperCaseLetter)
  .regex(/[a-z]/, AuthMessages.AddLowerCaseLetter)
  .regex(/\d/, AuthMessages.AddDigit);
