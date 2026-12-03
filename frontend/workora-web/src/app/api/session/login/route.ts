import type { NextRequest } from 'next/server';
import { session } from '@/lib/session';

export const POST = (request: NextRequest) => session.login(request);
