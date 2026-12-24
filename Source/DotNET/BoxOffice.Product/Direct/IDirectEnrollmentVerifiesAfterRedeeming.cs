// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Product.Direct;

/// <summary>
/// What an <see cref="IDirectEnrollment"/> may also implement to tell a refusal the authority made to the credentials a code just replaced
/// from one made to the new ones, and to look at the link without waiting for it. One that does not implement it is verified with <see cref="IDirectEnrollment.Verify(CancellationToken)"/> only.
/// </summary>
public interface IDirectEnrollmentVerifiesAfterRedeeming
{
    /// <summary>
    /// Verifies the link right after a code was redeemed, so a refusal made to the credentials that were replaced is not held against the new
    /// ones; the link is given time to connect instead.
    /// </summary>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="DirectLinkHealth"/>.</returns>
    Task<DirectLinkHealth> VerifyAfterRedeeming(CancellationToken cancellationToken);

    /// <summary>
    /// Verifies the link as it is now, without giving it time to connect, as a page that is opened must not wait for a link that is not working.
    /// </summary>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="DirectLinkHealth"/>.</returns>
    Task<DirectLinkHealth> VerifyAtOnce(CancellationToken cancellationToken);
}
