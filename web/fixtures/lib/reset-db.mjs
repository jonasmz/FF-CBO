import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

import { loadConfig, run } from './config.mjs';

const repositoryRoot = fileURLToPath(new URL('../../../', import.meta.url));
const projects = ['--project', 'src/BuenaOnda.Infrastructure', '--startup-project', 'src/BuenaOnda.Api'];

async function apiIsRunning(apiUrl) {
    try {
        await fetch(`${apiUrl}/health/live`, { redirect: 'manual', signal: AbortSignal.timeout(3000) });
        return true;
    } catch (error) {
        // Una API colgada también cuenta como en marcha.
        return error.name === 'TimeoutError';
    }
}

run(async () => {
    const { apiUrl, connectionString } = loadConfig();

    if (await apiIsRunning(apiUrl)) {
        throw new Error(`Hay una API respondiendo en ${apiUrl}. Detenerla antes de recrear la base.`);
    }

    // La variable de entorno tiene prioridad sobre user-secrets: los comandos solo tocan la base de fixtures.
    const env = { ...process.env, ConnectionStrings__Default: connectionString };
    const steps = [
        ['tool', 'restore'],
        ['ef', 'database', 'drop', '--force', ...projects],
        ['ef', 'database', 'update', ...projects]
    ];

    for (const args of steps) {
        const { status, error } = spawnSync('dotnet', args, { cwd: repositoryRoot, env, stdio: 'inherit' });

        if (error || status !== 0) {
            throw new Error(`Falló "dotnet ${args.slice(0, 3).join(' ')}".`);
        }
    }

    console.log('Base de fixtures recreada. Arrancar la API contra ella y cargar un dataset.');
});
