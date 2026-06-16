/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{js,ts,jsx,tsx}'],
  theme: {
    extend: {
      colors: {
        minsa: {
          green: '#1B5E20',
          light: '#F5F8F5',
          dark: '#0d3d12'
        },
        cred: {
          ok: '#1cc88a',
          warn: '#f6c23e',
          danger: '#e74a3b',
          info: '#4e73df'
        }
      },
      fontFamily: {
        sans: ['Source Sans Pro', 'system-ui', 'sans-serif']
      }
    }
  },
  plugins: []
};
