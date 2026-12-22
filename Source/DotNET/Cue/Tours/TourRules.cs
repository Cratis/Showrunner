// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Cue.Tours;

/// <summary>
/// Common validation rules for guided tours.
/// </summary>
internal static class TourRules
{
    /// <summary>
    /// Requires the tour to be one the application has.
    /// </summary>
    /// <typeparam name="T">The type being validated.</typeparam>
    /// <param name="rule">The tour rule builder.</param>
    /// <param name="options">The options naming the tours the application has.</param>
    /// <returns>The rule builder for continuation.</returns>
    public static IRuleBuilderOptions<T, string> MustBeATourTheApplicationHas<T>(this IRuleBuilder<T, string> rule, IOptions<CueOptions> options) =>
        rule.Must(tour => !string.IsNullOrWhiteSpace(tour) && options.Value.Has(tour))
            .WithMessage("The tour must be one of the guided tours the application has.");
}
