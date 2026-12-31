// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// What the per-application Cratis Identity of a <see cref="Performance"/> and its AuthProxy share: the key AuthProxy signs its calls to the service
/// with, and the certificate authority and server certificate the service answers over HTTPS with. It is the service's own: nothing of it is the
/// material of the hop to the application.
/// </summary>
/// <param name="Current">The key AuthProxy signs with now.</param>
/// <param name="Previous">The keys it signed with before, newest first, which the service still verifies while pods roll.</param>
/// <param name="Authority">The certificate authority that issues the server certificate.</param>
/// <param name="PreviousAuthorities">The certificates of the authorities it replaced, newest first, still trusted while pods roll.</param>
/// <param name="Server">The server certificate of the service.</param>
/// <param name="Tenants">The key AuthProxy signs its calls for the tenants a person may enter with. AuthProxy refuses one key for both the tenants and the roles, because an authority does not borrow trust from tenant selection. Absent in material stored before it existed, and made the next time the material is ensured.</param>
public record IdentityMaterial(
    ForwardedIdentityKey Current,
    IReadOnlyList<ForwardedIdentityKey> Previous,
    CertificateMaterial Authority,
    IReadOnlyList<string> PreviousAuthorities,
    CertificateMaterial Server,
    ForwardedIdentityKey? Tenants = null);
