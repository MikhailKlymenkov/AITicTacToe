/**
 * Settings for the production build (`ng build`), which replaces environment.ts with this file (see angular.json).
 * The frontend is hosted separately from the Backend, so requests go to the Backend's own address; the Backend
 * allows this origin through its CORS settings.
 */
export const environment = {
  backendUrl: 'https://aitictactoe-api.azurewebsites.net',
};
