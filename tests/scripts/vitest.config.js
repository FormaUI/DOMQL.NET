import { defineConfig } from 'vitest/config';

// A path in the forward slashes Vite matches aliases by, decoded from its URL so a space in the checkout path resolves.
const resolved = path => decodeURIComponent(new URL(path, import.meta.url).pathname);

// The DOMQL checkout DOMQL.NET builds against: the one DOMQL_SOURCE names, or formaui-net.DOMQL beside this repository.
const domqlSource = process.env.DOMQL_SOURCE ? resolved(`file:///${process.env.DOMQL_SOURCE.replace(/\\/g, '/')}/`) : resolved('../../../formaui-net.DOMQL/');

// The bundle the browser module imports beside it, read as the DOMQL sources it is bundled from.
export default defineConfig({
    resolve: {
        alias: [{ find: /^\.\.\/domql\/domql\.js$/, replacement: `${domqlSource}src/domql.js` }],
    },
    server: {
        fs: { allow: [resolved('../../'), domqlSource] },
    },
    test: {
        environment: 'happy-dom',
        include: ['**/*.test.js'],
    },
});
