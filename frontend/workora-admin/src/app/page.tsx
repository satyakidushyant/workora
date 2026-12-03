import { redirect } from 'next/navigation';

/** The middleware sends signed-in users to the dashboard; this is the fallback. */
export default function Home() {
  redirect('/login');
}
