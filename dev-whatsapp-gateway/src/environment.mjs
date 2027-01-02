export function assertDevelopment(environment) {
  if (environment.ASPNETCORE_ENVIRONMENT !== 'Development' || environment.NODE_ENV !== 'development') {
    throw new Error('The QR WhatsApp gateway runs only in Development.');
  }
}
