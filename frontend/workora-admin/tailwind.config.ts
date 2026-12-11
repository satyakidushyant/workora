import type { Config } from 'tailwindcss';
import preset from '../packages/shared/tailwind.preset';

const config: Config = {
  presets: [preset as Config],
  content: ['./src/**/*.{ts,tsx}', '../packages/shared/**/*.{ts,tsx}'],
  plugins: [],
};

export default config;
