// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// Validates the rehearsal settings of a Performance and what the signed hop from AuthProxy to the application needs.
/// </summary>
public static class RehearsalsValidator
{
    /// <summary>
    /// Adds the problems with the rehearsal settings.
    /// </summary>
    /// <param name="spec">The spec.</param>
    /// <param name="problems">The list to add to.</param>
    public static void Validate(PerformanceSpec spec, ICollection<string> problems)
    {
        var rehearsals = spec.Rehearsals;
        if ((rehearsals.Selection || rehearsals.SelectionSource is not null) && !ForwardedIdentityContract.IsSigned(spec))
        {
            problems.Add("rehearsals.selection and rehearsals.selectionSource need authProxy.enabled in front of an application the Performance runs, not a gateway or a published Stage application: a rehearsal is forwarded only over the signed hop to it.");
        }

        if (rehearsals.Switching && (GatewayMode.IsGateway(spec) || PublishedStageContract.IsPublished(spec)))
        {
            problems.Add("rehearsals.switching is a setting of an application the Performance runs, not of a gateway or a published Stage application.");
        }

        if (rehearsals.SelectionSource is { } source)
        {
            ValidateSource(source, problems);
        }

        if (ForwardedIdentityContract.IsSigned(spec) && spec.Application.Port == ForwardedIdentityContract.HttpsPort)
        {
            problems.Add($"application.port may not be {ForwardedIdentityContract.HttpsPort}: the application serves AuthProxy over HTTPS on that port.");
        }
    }

    static void ValidateSource(RehearsalSelectionSourceSpec source, ICollection<string> problems)
    {
        // AuthProxy allows HTTP only in its LocalDevelopment profile, which nothing in a cluster runs in.
        if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps || url.UserInfo.Length > 0 || url.Fragment.Length > 0)
        {
            problems.Add("rehearsals.selectionSource.url must be an absolute https URL without user information or fragment.");
        }

        if (string.IsNullOrWhiteSpace(source.Credential.Name))
        {
            problems.Add("rehearsals.selectionSource.credential.name is required: the source is polled with a credential from a Secret.");
        }
    }
}
