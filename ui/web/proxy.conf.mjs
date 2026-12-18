// Local dev only: the Angular dev server forwards /api to the BFF, as the browser will in production.
// Aspire injects the BFF address through WithReference(bff).
const target =
  process.env['services__bff__https__0'] ??
  process.env['services__bff__http__0'] ??
  'https://localhost:7140';

export default {
  '/api': { target, secure: false, changeOrigin: true },
};
