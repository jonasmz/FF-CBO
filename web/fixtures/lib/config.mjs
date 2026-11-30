// Variables de los fixtures y protecciones: solo servicios locales y una base propia.
import { existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const envFile = fileURLToPath(new URL('../.env', import.meta.url));
const localHosts = ['localhost', '127.0.0.1'];

function required(name) {
    const value = process.env[name];

    if (!value) {
        throw new Error(`Falta la variable ${name}. Ver fixtures/.env.example.`);
    }

    return value;
}

function localUrl(name) {
    const url = new URL(required(name));

    if (!localHosts.includes(url.hostname)) {
        throw new Error(`${name} debe apuntar a ${localHosts.join(' o ')}.`);
    }

    return url.origin;
}

function fixturesConnectionString() {
    const value = required('FIXTURES_CONNECTION_STRING');

    // Con comillas, un ";" podría quedar dentro de un valor y engañar la comprobación del nombre.
    if (/["']/.test(value)) {
        throw new Error('FIXTURES_CONNECTION_STRING no admite comillas dentro de la cadena.');
    }

    const databases = value
        .split(';')
        .map((part) => part.split('='))
        .filter(([key]) => ['database', 'db'].includes(key.trim().toLowerCase()))
        .map(([, ...rest]) => rest.join('=').trim());

    if (databases.length !== 1 || !databases[0].includes('fixtures')) {
        throw new Error('FIXTURES_CONNECTION_STRING debe nombrar una sola base y su nombre debe contener "fixtures".');
    }

    return value;
}

export function loadConfig() {
    if (existsSync(envFile)) {
        process.loadEnvFile(envFile);
    }

    return {
        connectionString: fixturesConnectionString(),
        apiUrl: localUrl('FIXTURES_API_URL'),
        mailpitUrl: localUrl('FIXTURES_MAILPIT_URL'),
        /** Se leen al usarlas: reset-db no las necesita. */
        get admin() {
            return { email: required('FIXTURES_ADMIN_EMAIL'), password: required('FIXTURES_ADMIN_PASSWORD') };
        },
        get userPassword() {
            return required('FIXTURES_USER_PASSWORD');
        }
    };
}

/** Termina el proceso con el mensaje del error, sin traza. */
export function run(main) {
    main().catch((error) => {
        console.error(`Error: ${error.message}`);
        process.exitCode = 1;
    });
}
