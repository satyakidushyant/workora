import { redirect } from 'next/navigation';

export default function MyIndex() {
  redirect('/app/my/today');
}
