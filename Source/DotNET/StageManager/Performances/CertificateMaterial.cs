// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// A certificate and its private key. The private key never leaves a Secret.
/// </summary>
/// <param name="CertificatePem">The certificate in PEM.</param>
/// <param name="PrivateKeyPem">The unencrypted PKCS#8 private key in PEM.</param>
public record CertificateMaterial(string CertificatePem, string PrivateKeyPem);
