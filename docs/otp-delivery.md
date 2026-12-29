# OTP delivery modes

The same `OtpService` generates a fresh random OTP and verifies its HMAC hash
in Redis in both modes. The provider changes only how the code is delivered;
the API request and response formats are unchanged.

| `OtpDelivery__Provider` | Environment | Delivery |
| --- | --- | --- |
| `WhatsApp` (default) | Any | WhatsApp Cloud API; configure phone number ID, access token, and approved template. |
| `Mock` | Development only | Log the generated code to the API console. No WhatsApp credentials are required. |

Setting `Mock` in any other environment stops the API during startup. An
unknown provider name also stops startup. Mock mode does not skip OTP
verification or return the OTP in an API response. The Redis store contains
only the HMAC hash, not the plaintext code.

## Run locally with Mock delivery

In the backend's ignored `.env`, set `OtpDelivery__Provider=Mock`. Keep the
existing database, Redis, JWT, and OTP hashing-key settings. Docker Compose
sets `ASPNETCORE_ENVIRONMENT=Development` for the API. WhatsApp settings can
be blank in this mode.

```powershell
docker compose up -d --build api
docker compose logs -f api
```

Start registration or password sign-in, then call the existing OTP send
endpoint (or use the frontend). Read the fresh code in the API logs next to
`Development mock OTP for phone ending ...`, and enter that code in the
existing verification form. The code changes with each send; `123456` is
not a special or guaranteed value. Never expose development OTP logs to
other users.

## Switch back to WhatsApp

Set `OtpDelivery__Provider=WhatsApp` and fill in
`WhatsApp__PhoneNumberId`, `WhatsApp__AccessToken`, and
`WhatsApp__TemplateName` in `.env`. The Meta account must also allow the
recipient and the template must match the message components. Recreate the
API to load the new environment values:

```powershell
docker compose up -d --force-recreate api
```

For local `dotnet run` outside Docker, set `OtpDelivery:Provider` with user
secrets or an environment variable. The app's effective hosting environment
must be Development for Mock mode; set `ASPNETCORE_ENVIRONMENT=Development`
before starting the API.
