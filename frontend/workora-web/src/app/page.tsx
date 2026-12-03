import { redirect } from 'next/navigation';

/** The middleware sends signed-in users to their area; this is the fallback. */
export default function Home() {
  redirect('/login');
}
