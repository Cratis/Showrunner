// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// The certificates of the hop from AuthProxy to the application: a certificate authority of the Performance's own, the certificate the application serves HTTPS with and the client certificate AuthProxy presents.
/// </summary>
/// <param name="Authority">The certificate authority that issues the other two.</param>
/// <param name="PreviousAuthorities">The certificates of the authorities it replaced, newest first, still trusted while pods roll.</param>
/// <param name="Application">The server certificate of the application's Service.</param>
/// <param name="AuthProxy">The client certificate of AuthProxy.</param>
public record BackendCertificates(CertificateMaterial Authority, IReadOnlyList<string> PreviousAuthorities, CertificateMaterial Application, CertificateMaterial AuthProxy);
