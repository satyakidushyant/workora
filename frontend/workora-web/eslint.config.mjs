import { dirname } from 'path';
import { fileURLToPath } from 'url';
import { FlatCompat } from '@eslint/eslintrc';

const compat = new FlatCompat({ baseDirectory: dirname(fileURLToPath(import.meta.url)) });

const eslintConfig = [
  ...compat.extends('next/core-web-vitals', 'next/typescript'),
  {
    rules: {
      // All HTTP goes through src/lib/axios.ts (Comprehensive Docs §2.2).
      'no-restricted-globals': ['error', { name: 'fetch', message: 'Use a service over src/lib/axios.ts.' }],
    },
  },
  {
    files: ['src/app/api/**/*.ts', 'src/lib/server/**/*.ts'],
    rules: { 'no-restricted-globals': 'off' },
  },
  { ignores: ['.next/**', 'node_modules/**', 'next-env.d.ts'] },
];

export default eslintConfig;
