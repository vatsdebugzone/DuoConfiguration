This folder will contain a React UI to validate DuoConfigurationApi authentication flows.

Instructions to create the React app locally:

1. In the repository root run:
   npx create-react-app ui --template cra-template-pwa

2. Or use Vite:
   npm create vite@latest ui --template react

3. From `ui` folder install dependencies and run:
   npm install
   npm run dev

The example will call backend at http://localhost:5000 by default. Adjust CORS origins in Program.cs if needed.
