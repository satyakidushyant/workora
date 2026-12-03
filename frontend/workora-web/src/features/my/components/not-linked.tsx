import { Alert } from '@workora/shared/components/ui/feedback';

/** Shown on self-service pages when the user has no employee record in the active company. */
export function NotLinked() {
  return (
    <Alert tone="info" title="No employee record">
      Your user account is not linked to an employee in this company, so there is nothing to show here. Ask HR to link your account.
    </Alert>
  );
}
