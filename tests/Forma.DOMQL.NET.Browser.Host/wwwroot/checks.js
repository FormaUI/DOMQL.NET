/**
 * checks — registers the loader of the module the checks load on request, `Desk`, whose event source `asks()` is answered by .NET and writes each answer on its element, then starts Blazor
 */

import { domql } from './_content/domql/domql.js';

domql.registerModuleLoader('Desk', () => domql.createModule('Desk', {
    types: [{
        name: 'DeskElements',
        kind: 'extension',
        target: 'Domql.Element',
        members: [{
            name: 'asks',
            kind: 'function',
            invokedBy: 'host',
            requestKind: 'subscription',
            result: 'Number',
            answers: 'String?',
            impl: ({ receiver, deliver }) => {
                let asked = 0;
                const ask = () => {
                    asked += 1;
                    deliver(asked).then(answer => receiver.setAttribute('data-answer', answer ?? ''));
                };

                receiver.addEventListener('click', ask);

                return { stop: () => receiver.removeEventListener('click', ask) };
            },
        }],
    }],
}));

globalThis.Blazor.start();
