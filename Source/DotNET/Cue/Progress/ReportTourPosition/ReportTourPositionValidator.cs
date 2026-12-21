// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Options;

namespace Cratis.Showrunner.Cue.Progress.ReportTourPosition;

/// <summary>
/// Validates <see cref="ReportTourPosition"/>.
/// </summary>
public class ReportTourPositionValidator : CommandValidator<ReportTourPosition>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReportTourPositionValidator"/> class.
    /// </summary>
    /// <param name="options">The <see cref="CueOptions"/>, naming the tours the application has.</param>
    public ReportTourPositionValidator(IOptions<CueOptions> options)
    {
        RuleFor(_ => _.Tour).MustBeATourTheApplicationHas(options.Value);
        RuleFor(_ => _.Chapter).Must(chapter => chapter is not null && !string.IsNullOrWhiteSpace(chapter))
            .WithMessage("The chapter must be named.");
        RuleFor(_ => _.Line).GreaterThanOrEqualTo(0);
    }
}
