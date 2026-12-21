// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Cue.Progress.FinishTour;

/// <summary>
/// Validates <see cref="FinishTour"/>.
/// </summary>
public class FinishTourValidator : CommandValidator<FinishTour>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FinishTourValidator"/> class.
    /// </summary>
    /// <param name="options">The <see cref="CueOptions"/>, naming the tours the application has.</param>
    public FinishTourValidator(IOptions<CueOptions> options) =>
        RuleFor(_ => _.Tour).MustBeATourTheApplicationHas(options.Value);
}
