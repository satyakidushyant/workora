'use client';

export default function GlobalError({ error, reset }: { error: Error & { digest?: string }; reset: () => void }) {
  return (
    <div className="flex min-h-screen flex-col items-center justify-center gap-3 p-6 text-center">
      <h1 className="text-2xl font-semibold">Something went wrong</h1>
      <p className="text-sm text-slate-500">{error.digest ? `Reference: ${error.digest}` : 'Please try again.'}</p>
      <button onClick={reset} className="mt-2 text-sm font-medium text-brand-600 hover:underline">Try again</button>
    </div>
  );
}
