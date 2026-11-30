// Uso: pnpm fixtures:verify <FX-id>. Consulta la API y termina con error si difiere de lo esperado.
import { readdirSync } from 'node:fs';

import { signIn } from './lib/api.mjs';
import { loadConfig, run } from './lib/config.mjs';

/** Cada archivo de checks/ exporta por defecto sus verificaciones, indexadas por FX-id. */
async function allChecks() {
    const checks = {};

    for (const file of readdirSync(new URL('checks/', import.meta.url)).filter((name) => name.endsWith('.mjs'))) {
        Object.assign(checks, (await import(`./checks/${file}`)).default);
    }

    return checks;
}

run(async () => {
    const id = process.argv[2];
    const checks = await allChecks();

    if (!Object.hasOwn(checks, id)) {
        throw new Error(`Uso: pnpm fixtures:verify <FX-id>. Con verificación: ${Object.keys(checks).join(', ')}.`);
    }

    const config = loadConfig();
    const api = await signIn(config.apiUrl, config.admin);
    let failures = 0;

    const expect = (label, actual, expected) => {
        const ok = actual === expected;
        if (!ok) failures++;
        console.log(ok ? `✓ ${label}: ${actual}` : `✗ ${label}: se esperaba ${expected} y hay ${actual}`);
    };

    await checks[id]({ api, expect });

    if (failures > 0) {
        throw new Error(`${id} no pasa: ${failures} diferencias.`);
    }

    console.log(`${id} pasa.`);
});
