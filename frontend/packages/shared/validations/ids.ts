import { z } from 'zod';

/** A required reference by uuid: every record is known to the API by uuid only (FR-AC.17). An empty choice fails with `message`. */
export const uuidRef = (message: string) => z.guid({ error: message });

/** An optional reference by uuid: null when nothing is chosen. */
export const optionalUuidRef = z.guid().nullable();
