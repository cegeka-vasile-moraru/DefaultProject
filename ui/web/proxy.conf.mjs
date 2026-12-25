// Local dev only: the Angular dev server forwards /api to the BFF, as the browser will in production.
// Aspire injects the BFF address through WithReference(bff).
const target =
  process.env['services__bff__https__0'] ??
  process.env['services__bff__http__0'] ??
  'https://localhost:7140';

export default {
  // xfwd: the BFF needs the browser's own address, or Auth0 would send it back to the BFF's.
  '/api': { target, secure: false, changeOrigin: true, xfwd: true },
};
