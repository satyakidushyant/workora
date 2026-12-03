import { dirname } from 'path';
import { fileURLToPath } from 'url';
import { FlatCompat } from '@eslint/eslintrc';

const compat = new FlatCompat({ baseDirectory: dirname(fileURLToPath(import.meta.url)) });

const eslintConfig = [
  ...compat.extends('next/core-web-vitals', 'next/typescript'),
  {
    settings: { next: { rootDir: '.' } },
    rules: {
      // All HTTP goes through lib/axios.ts (Comprehensive Docs §2.2).
      'no-restricted-globals': ['error', { name: 'fetch', message: 'Use a service over lib/axios.ts.' }],
      '@next/next/no-html-link-for-pages': 'off',
    },
  },
  { files: ['lib/server/**/*.ts'], rules: { 'no-restricted-globals': 'off' } },
  { ignores: ['node_modules/**'] },
];

export default eslintConfig;
