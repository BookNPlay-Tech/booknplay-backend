const indianMobile = /^91[6-9][0-9]{9}$/;

export function validRecipient(value) {
  const digits = typeof value === 'string' ? value.replace(/^\+/, '') : '';
  return indianMobile.test(digits) ? digits : null;
}
