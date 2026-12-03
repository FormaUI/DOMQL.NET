import { afterEach, beforeEach, describe, it, expect } from 'vitest';
import { connect } from '../../src/Forma.DOMQL.NET/wwwroot/domql.dotnet.js';

/** Settles once the current task and those it queued at once have run. */
const nextTask = () => new Promise(resolve => setTimeout(resolve, 0));

describe('the connection a .NET application opens', () => {
    let calls;
    let connection;
    let panel;

    beforeEach(() => {
        calls = [];
        document.body.innerHTML = '<div id="panel"></div>';
        panel = document.getElementById('panel');
        globalThis.DotNet = { createJSStreamReference: bytes => ({ utf8: new TextDecoder().decode(bytes) }) };

        const receiver = {
            invokeMethodAsync: (name, transfer) => {
                calls.push([name, transfer]);

                return Promise.resolve([null]);
            },
        };

        connection = connect(receiver, { textBudget: 120 });
    });

    afterEach(() => {
        connection.close();
        delete globalThis.DotNet;
        document.body.innerHTML = '';
    });

    it('carries .NET\'s requests, and hands each batch of deliveries to the receiver\'s ReceiveAsync as data within the budget and as a stream of its UTF-8 bytes beyond it', async () => {
        const query = { key: 'count', text: '{ count = panel.children.count }' };

        expect(await connection.requestAsync([{ request: 'watch', handle: 1, query, bindings: { panel }, options: { schedule: 'immediate' } }])).toEqual({ answers: [{ snapshot: { count: 0 } }] });

        panel.append(document.createElement('b'));
        await nextTask();

        expect(calls).toEqual([['ReceiveAsync', { deliveries: [{ handle: 1, generation: 0, changes: [{ op: 'replace', path: '/count', value: 1 }] }] }]]);

        await connection.requestAsync([{ request: 'watch', handle: 2, query: { key: 'label', text: '{ label = panel["data-label"] }' }, bindings: { panel }, options: { schedule: 'immediate' } }]);
        panel.setAttribute('data-label', 'x'.repeat(200));
        await nextTask();

        expect(calls[1]).toEqual(['ReceiveAsync', { stream: { utf8: `[{"handle":2,"generation":0,"changes":[{"op":"replace","path":"/label","value":"${'x'.repeat(200)}"}]}]` } }]);
    });

    it('carries out a subscription\'s reactions, given in the connection\'s form, inside the event\'s delivery and before .NET hears the event', async () => {
        document.body.insertAdjacentHTML('beforeend', '<input id="field">');

        const field = document.getElementById('field');
        const heard = [];
        const reacting = connect({
            invokeMethodAsync: (name, transfer) => {
                heard.push([name, transfer, document.activeElement === field]);

                return Promise.resolve([null]);
            },
        });

        try {
            const answers = await reacting.requestAsync([{
                request: 'subscribe', handle: 1, owner: 'panel', query: { key: 'clicks', text: 'panel.on("click") { kind = "click" }' }, bindings: { panel },
                options: { reactions: [{ query: { key: 'focus', text: 'field.focus()' }, bindings: { field } }] },
            }]);

            expect(answers).toEqual({ answers: [{}] });

            panel.click();
            await nextTask();

            expect(heard).toEqual([['ReceiveAsync', { deliveries: [{ handle: 1, generation: 0, event: { kind: 'click' } }] }, true]]);
        } finally {
            reacting.close();
        }
    });

    it('answers a batch of requests as data within the budget and as a stream of its answers\' UTF-8 bytes beyond it', async () => {
        const query = { key: 'label', text: '{ label = panel["data-label"] }' };

        panel.setAttribute('data-label', 'short');

        expect(await connection.requestAsync([{ request: 'watch', handle: 1, query, bindings: { panel }, options: { schedule: 'immediate' } }])).toEqual({ answers: [{ snapshot: { label: 'short' } }] });

        panel.setAttribute('data-label', 'x'.repeat(200));

        expect(await connection.requestAsync([{ request: 'evaluate', handle: 2, query: 'label', bindings: { panel } }])).toEqual({ stream: { utf8: `[{"value":{"label":"${'x'.repeat(200)}"}}]` } });
    });
});
