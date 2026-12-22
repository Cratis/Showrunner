// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/**
 * Puts values into a text: each `{name}` is replaced by the value of that name.
 * @param text The text.
 * @param values The values by name.
 * @returns The text with the values in.
 */
export const format = (text: string, values: Record<string, string | number>): string =>
    text.replace(/\{(\w+)\}/g, (match, name: string) => (name in values ? String(values[name]) : match));
