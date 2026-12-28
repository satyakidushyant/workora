const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

/**
 * Whether a text is a uuid. Employees, users, roles, documents, payroll runs, the HR modules (recruitment to policies) and the company structure are known by uuid only (FR-AC.17), so an address with
 * anything else, such as an old bookmark with a number, points at nothing.
 */
export const isUuid = (value: string | undefined | null): value is string => !!value && UUID.test(value);
