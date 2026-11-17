# Authentication policy

PromeRotation-Rebuilt will not introduce a separate end-user activation or authentication-code requirement.

- No product activation code, license key, one-time password, or account sign-in is required.
- No online activation, periodic entitlement check, or remote lockout is part of the design.
- Core configuration and user data remain local-first; offline use is not blocked by a product-owned authentication service.
- Updates are user-controlled; telemetry is off by default.

This policy does not remove authentication or permissions required by GitHub, the operating system, the host application, or an upstream SDK. It does not bypass host access controls, anti-cheat protections, or platform security. Optional network features must be opt-in and must not be required for core offline functionality.
