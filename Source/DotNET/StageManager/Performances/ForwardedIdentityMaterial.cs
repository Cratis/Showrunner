// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// What AuthProxy and the application share to sign and verify forwarded identity, and to protect the hop between them.
/// </summary>
/// <param name="Current">The key AuthProxy signs with.</param>
/// <param name="Previous">The keys it signed with before, newest first, which the application still accepts while pods roll.</param>
/// <param name="Certificates">The certificates of the hop.</param>
public record ForwardedIdentityMaterial(ForwardedIdentityKey Current, IReadOnlyList<ForwardedIdentityKey> Previous, BackendCertificates Certificates);
