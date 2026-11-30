// Uso: pnpm fixtures:load <dataset>. Carga el dataset y los anteriores sobre una base recién migrada.
import { readdirSync } from 'node:fs';

import { apiClient, mailbox, signIn } from './lib/api.mjs';
import { loadConfig, run } from './lib/config.mjs';

const available = readdirSync(new URL('datasets/', import.meta.url))
    .filter((file) => file.endsWith('.mjs'))
    .map((file) => file.slice(0, -'.mjs'.length));

/** El dataset pedido precedido por todos los que necesita. */
async function chainOf(name) {
    const chain = [];

    while (name) {
        const dataset = await import(`./datasets/${name}.mjs`);
        chain.unshift({ name, load: dataset.load });
        name = dataset.parent;
    }

    return chain;
}

async function assertFreshDatabase(api) {
    const total = async (path) => (await api.get(`${path}?page=1&pageSize=1`)).total;
    const expected = { '/users': 1, '/employees': 0, '/categories': 0, '/tables': 0, '/ingredients': 0, '/cash-sessions': 0 };

    for (const [path, count] of Object.entries(expected)) {
        if ((await total(path)) !== count) {
            throw new Error('La base ya tiene datos. Detener la API, ejecutar ./fixtures/reset-db.sh y arrancarla de nuevo.');
        }
    }
}

run(async () => {
    const name = process.argv[2];

    if (!available.includes(name)) {
        throw new Error(`Uso: pnpm fixtures:load <dataset>. Disponibles: ${available.join(', ')}.`);
    }

    const config = loadConfig();
    const api = await signIn(config.apiUrl, config.admin);
    await assertFreshDatabase(api);

    let cashierSession;
    const context = {
        config,
        api,
        anonymous: apiClient(config.apiUrl),
        mail: mailbox(config.mailpitUrl),
        cashier: () => (cashierSession ??= signIn(config.apiUrl, { email: 'cajero@fixtures.local', password: config.userPassword }))
    };

    for (const dataset of await chainOf(name)) {
        await dataset.load(context);
        console.log(`✓ ${dataset.name}`);
    }
});
