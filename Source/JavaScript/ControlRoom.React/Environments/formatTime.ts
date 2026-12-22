// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/**
 * Writes a moment for a person.
 * @param value The moment, as the proxy gives it.
 * @param locale The language; the browser's when not given.
 * @returns The text, or an empty one when there is no moment.
 */
export const formatTime = (value: Date | string | null | undefined, locale?: string): string => {
    if (value === null || value === undefined || value === '') {
        return '';
    }

    const date = value instanceof Date ? value : new Date(value);
    return Number.isNaN(date.getTime()) ? '' : date.toLocaleString(locale, { dateStyle: 'medium', timeStyle: 'short' });
};
