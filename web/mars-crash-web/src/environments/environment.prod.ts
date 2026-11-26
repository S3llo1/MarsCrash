// Production build (ng build): swapped in for environment.ts by angular.json fileReplacements.
// Set apiUrl to the deployed API, keeping the trailing /api/. The SignalR hub is derived from it (/hubs/reports).
export const environment = {
  production: true,
  apiUrl: 'https://<api-app>.azurewebsites.net/api/',
};
