// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Showrunner.BoxOffice.Receiving;

/// <summary>
/// Tells whom the operator addressed an event in the inbox to.
/// </summary>
/// <remarks>
/// The subscription filters by audience, but it is not the only way into the inbox: a subscription kept by an earlier
/// version of Box Office, or by another part of the application, delivers to the same one without that filter.
/// </remarks>
internal static class OperatorAddressing
{
    /// <summary>
    /// Determines whether the operator addressed an event to other products only.
    /// </summary>
    /// <param name="context">The context of the event in the inbox.</param>
    /// <param name="productAudience">The audience that identifies the product.</param>
    /// <returns>True if it is for another product; false if it is for this one, or addressed to nobody.</returns>
    internal static bool IsForAnotherProduct(this EventContext context, string? productAudience)
    {
        var audiences = context.NamedTags.Where(tag => tag.Name == WellKnownTags.Audience).ToArray();
        return audiences.Length > 0 && !audiences.Any(tag => tag.Value == productAudience);
    }
}
