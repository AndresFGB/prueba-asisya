export const fakeToken = (expiresAtMs = Date.now() + 3_600_000) =>
    `cabecera.${btoa(JSON.stringify({ exp: Math.floor(expiresAtMs / 1000) }))}.firma`;
