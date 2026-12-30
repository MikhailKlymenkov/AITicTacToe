/**
 * Settings for development and tests. The Backend address is empty: requests go to the same origin, where the
 * Angular dev server proxies `/api` and `/hubs` to the local Backend (see proxy.conf.json).
 */
export const environment = {
  backendUrl: '',
};
