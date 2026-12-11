import type { Config } from 'tailwindcss';

/**
 * Workora look shared by the portal and the admin panel: warm cream surfaces, a honey-yellow accent
 * and charcoal for primary actions. `brand-600`/`brand-700` are CSS variables (globals.css) so that
 * primary actions are charcoal in the light theme and honey in the dark theme.
 */
const preset: Partial<Config> = {
  darkMode: 'class',
  theme: {
    extend: {
      colors: {
        brand: {
          50: '#fffbeb', 100: '#fdf2c4', 200: '#fbe68f', 300: '#f8d75a', 400: '#f4c93a', 500: '#e6b422',
          600: 'rgb(var(--brand-600) / <alpha-value>)', 700: 'rgb(var(--brand-700) / <alpha-value>)',
          800: '#3f3a2a', 900: '#4a3f14', 950: '#2b2610',
        },
        honey: '#f8d75a',
        ink: '#26262a',
      },
      borderRadius: { xl: '0.875rem', '2xl': '1.25rem', '3xl': '1.75rem' },
      fontFamily: { sans: ['var(--font-sans)', 'Outfit', 'ui-sans-serif', 'system-ui', '-apple-system', 'Segoe UI', 'Roboto', 'sans-serif'] },
      backgroundImage: {
        hatch: 'repeating-linear-gradient(135deg, rgb(148 163 184 / 0.45) 0 2px, transparent 2px 7px)',
      },
    },
  },
};

export default preset;
