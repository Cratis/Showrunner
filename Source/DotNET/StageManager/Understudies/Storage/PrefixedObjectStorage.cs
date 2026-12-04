// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace Cratis.Showrunner.StageManager.Understudies.Storage;

/// <summary>
/// Confines an <see cref="IObjectStorage"/> to a prefix. Everything the Understudy writes, lists, opens, deletes and links to is under the prefix, and the keys it
/// sees are relative to it. This is what lets an Understudy share a bucket with backups made some other way: the pruner and the catalog cannot reach what is not
/// under the prefix, so they can neither list it nor remove it.
/// </summary>
/// <param name="inner">The storage the prefix is applied to.</param>
/// <param name="prefix">The prefix, which must not be empty.</param>
public sealed class PrefixedObjectStorage(IObjectStorage inner, string prefix) : IObjectStorage, IDisposable
{
    readonly string _prefix = Normalize(prefix) is { Length: > 0 } normalized ? normalized : throw new ArgumentException("A prefix is needed.", nameof(prefix));

    /// <inheritdoc/>
    public string Provider => inner.Provider;

    /// <inheritdoc/>
    public bool SupportsSignedLinks => inner.SupportsSignedLinks;

    /// <summary>
    /// Normalizes a prefix to the form it is applied in: no leading slash and one trailing slash, or empty for none.
    /// </summary>
    /// <param name="prefix">The prefix as written in a spec.</param>
    /// <returns>The prefix.</returns>
    /// <exception cref="ArgumentException">Thrown when the prefix climbs out of the bucket or names an empty path segment.</exception>
    public static string Normalize(string? prefix)
    {
        var trimmed = (prefix ?? string.Empty).Trim().Trim('/');
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        if (trimmed.Split('/').Any(segment => segment.Length == 0 || string.Equals(segment, ".", StringComparison.Ordinal) || string.Equals(segment, "..", StringComparison.Ordinal)))
        {
            throw new ArgumentException("A prefix cannot hold empty, '.' or '..' segments.", nameof(prefix));
        }

        return trimmed + "/";
    }

    /// <inheritdoc/>
    public Task PutAsync(string key, Stream content, CancellationToken cancellationToken) => inner.PutAsync(Within(key), content, cancellationToken);

    /// <inheritdoc/>
    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken) => inner.OpenReadAsync(Within(key), cancellationToken);

    /// <inheritdoc/>
    public async IAsyncEnumerable<StoredObject> ListAsync(string prefix, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in inner.ListAsync(Within(prefix), cancellationToken))
        {
            if (item.Key.StartsWith(_prefix, StringComparison.Ordinal))
            {
                yield return item with { Key = item.Key[_prefix.Length..] };
            }
        }
    }

    /// <inheritdoc/>
    public Task DeleteAsync(string key, CancellationToken cancellationToken) => inner.DeleteAsync(Within(key), cancellationToken);

    /// <inheritdoc/>
    public Task<DownloadLink> CreateDownloadLinkAsync(string key, TimeSpan? validFor, CancellationToken cancellationToken) =>
        inner.CreateDownloadLinkAsync(Within(key), validFor, cancellationToken);

    /// <inheritdoc/>
    public Task<BucketState> InspectAsync(CancellationToken cancellationToken) => inner.InspectAsync(cancellationToken);

    /// <inheritdoc/>
    public Task<bool> TryEnforceExpiryAsync(int days, CancellationToken cancellationToken) => inner.TryEnforceExpiryAsync(days, cancellationToken);

    /// <inheritdoc/>
    public void Dispose() => (inner as IDisposable)?.Dispose();

    string Within(string key)
    {
        if (key.Split('/').Any(segment => string.Equals(segment, "..", StringComparison.Ordinal)))
        {
            throw new ArgumentException("A key cannot climb out of the prefix.", nameof(key));
        }

        return _prefix + key.TrimStart('/');
    }
}
