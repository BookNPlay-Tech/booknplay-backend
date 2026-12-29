# Authentication workflow

Registration and password sign-in begin without an existing session. Both
return a short-lived challenge; neither endpoint signs the caller in.

## Register with a phone number

1. `POST /api/auth/register` with username, password, full name, city, and an
   Indian mobile number in `+91XXXXXXXXXX` format. The response contains a
   `challengeId`. The account has **not** been created yet.
2. `POST /api/auth/otp/send` with `challengeId` and the same `phoneNumber`.
   The code is delivered through WhatsApp.
3. `POST /api/auth/otp/verify` with `challengeId`, `phoneNumber`, and `otp`.
   A successful verification consumes the challenge, creates the account,
   and sets the HttpOnly `bnp_access` and `bnp_refresh` cookies.

## Sign in with a password

1. `POST /api/auth/password` with username and password to obtain a
   `challengeId`. Checking the password does **not** create a session.
2. Use the same `otp/send` and `otp/verify` endpoints to verify the account's
   phone number. Verification creates the cookie session.

Challenges expire after 10 minutes; OTP codes expire after 5 minutes. Wait
for the resend cooldown before sending another code. If the challenge has
expired or the page has lost its challenge ID, start again from registration
or password sign-in. Registration/password attempts and OTP operations have
separate per-IP rate limits; a successful send also starts a per-phone resend
cooldown.

## Google and existing sessions

`POST /api/auth/google` validates a Google ID token and starts a cookie
session, or returns a linking challenge when that email already belongs to
an account. After signing in to that account, use the authenticated
`POST /api/auth/link/google` endpoint to complete the link.

`GET /api/auth/me`, `PUT /api/auth/profile`, and account-wide logout require
an authenticated access cookie. `POST /api/auth/refresh` uses the refresh
cookie to renew the session; `POST /api/auth/logout` revokes it.

Browser clients must send credentials and `X-BookNPlay: 1` on auth writes.
The request origin must also be allowed by the API's CORS configuration.

For local OTP delivery without Meta recipients, see [OTP delivery modes](otp-delivery.md).
