# OTP delivery modes

`OtpService` still generates random OTPs, stores only their HMAC hashes in Redis,
and verifies them with the existing expiration, cooldown, and attempt limits.
The delivery provider does not change the API endpoints or response formats.

| `OtpDelivery__Provider` (or `Otp__DeliveryMode`) | Environment | Delivery |
| --- | --- | --- |
| `WhatsApp` (default) | Any | Existing official Meta WhatsApp Cloud API and template. |
| `Mock` | Development only | Send through a QR-linked development WhatsApp number. |

If set, `Otp__DeliveryMode` takes precedence over `OtpDelivery__Provider`.
The QR provider and gateway reject non-Development environments at startup.
Meta credentials are not required for Development `Mock` mode. Codes are never
printed in API logs or returned by an API endpoint.

## Run Development QR delivery

Add your existing database, Redis, JWT, and OTP hashing configuration to the
backend's ignored `.env`. No destination number is configured in `.env`:

```env
OtpDelivery__Provider=Mock
```

The recipient is the phone number submitted through the existing frontend or
Swagger registration/login flow. `POST /api/auth/otp/send` requires a matching,
short-lived challenge before the backend forwards that number and its fresh OTP
to the private gateway. Existing registration validation accepts Indian `+91`
mobile numbers; the QR-linked WhatsApp sender can be from another country.
Existing rate limits and resend cooldown still apply. The Compose QR overlay
selects Mock mode even if `.env` otherwise selects WhatsApp.

From the backend directory, run:

```powershell
docker compose -f docker-compose.yml -f docker-compose.qr.yml up -d --build
docker compose -f docker-compose.yml -f docker-compose.qr.yml logs -f whatsapp-qr
```

The gateway prints a QR code in its logs. On the dedicated WhatsApp number's
phone, open **WhatsApp > Linked Devices > Link a Device** and scan the QR.
Wait for `Development WhatsApp linked and ready.` in gateway logs, then use
the existing frontend registration/login and OTP send/verification screens.
Verify that the recipient entered in the form receives the actual code. If
delivery fails while disconnected, wait for
reconnection or scan the new QR and request another OTP.

The gateway has no published TCP port. It communicates with the API through
a private Unix socket. Only the gateway mounts the WhatsApp session volume;
its linked-device credentials survive ordinary container restarts. Use
`docker compose -f docker-compose.yml -f docker-compose.qr.yml down` **without**
`-v` to preserve the session. Revoking the Linked Device clears its saved
session and displays a fresh QR. Keep gateway logs private because QR codes
grant access to the linked WhatsApp account.

## Production Meta delivery

Do not use the QR overlay in Production. Configure `OtpDelivery__Provider=WhatsApp`
(or `Otp__DeliveryMode=WhatsApp`) and the existing `WhatsApp__PhoneNumberId`,
`WhatsApp__AccessToken`, and `WhatsApp__TemplateName` values. The Meta provider
and its validation remain unchanged.
