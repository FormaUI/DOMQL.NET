/**
 * domql.dotnet — the connection a .NET application's DOMQL connection opens in the browser: DOMQL's own, in the bundle its package serves beside this one, delivering to the receiver .NET gives it
 */

import { domql } from '../domql/domql.js';

/**
 * The most the answers to a batch of requests, or a batch of deliveries, cross as data, in UTF-8 bytes, measured as a server's transport writes them: their JSON, escaped once more as its message carries
 * them as text. Beyond it, they cross as a stream of their JSON's UTF-8 bytes.
 */
const TEXT_BUDGET = 16 * 1024;

const encoder = new TextEncoder();

/**
 * Opens a connection whose deliveries reach the receiver's `ReceiveAsync`, each batch as `{ deliveries }`, or as `{ stream }` beyond the budget, answering what the receiver answers; and answers the object .NET
 * carries its requests through, whose `requestAsync` answers each batch of requests as `{ answers }`, or as `{ stream }` beyond the budget.
 * @param {{ invokeMethodAsync: (name: string, ...args: unknown[]) => Promise<unknown> }} receiver
 * @param {{ textBudget?: number }} [options]
 */
export function connect(receiver, { textBudget = TEXT_BUDGET } = {}) {
    /** A value as it crosses to .NET: under its name as data within the budget, and as a stream of its JSON's UTF-8 bytes beyond it. */
    const crossing = (name, value) => {
        const json = JSON.stringify(value);

        return encoder.encode(JSON.stringify(json)).length <= textBudget ? { [name]: value } : { stream: globalThis.DotNet.createJSStreamReference(encoder.encode(json)) };
    };

    const connection = domql.connect(deliveries => receiver.invokeMethodAsync('ReceiveAsync', crossing('deliveries', deliveries)));

    return {
        requestAsync: async requests => crossing('answers', await connection.requestAsync(requests)),
        close: () => connection.close(),
    };
}
