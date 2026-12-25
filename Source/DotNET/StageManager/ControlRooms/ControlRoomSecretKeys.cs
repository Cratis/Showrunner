// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// The keys of the Secrets of a control room.
/// </summary>
public static class ControlRoomSecretKeys
{
    /// <summary>The enrollment code, in the Secret the person or the application writes it to.</summary>
    public const string Code = "code";

    /// <summary>What the operator leaves in the enrollment Secret once the code is spent, so it is not asked for again.</summary>
    public const string Redeemed = "redeemed";

    /// <summary>The certificate.</summary>
    public const string Certificate = "tls.crt";

    /// <summary>The private key of the certificate.</summary>
    public const string PrivateKey = "tls.key";

    /// <summary>The authority certificate.</summary>
    public const string Authority = "ca.crt";

    /// <summary>The identity in the certificate.</summary>
    public const string Identity = "identity";

    /// <summary>The serial number of the certificate.</summary>
    public const string Serial = "serial";

    /// <summary>When the certificate was issued, as an ISO 8601 text.</summary>
    public const string IssuedAt = "issuedAt";

    /// <summary>When the certificate expires, as an ISO 8601 text.</summary>
    public const string NotAfter = "notAfter";

    /// <summary>The public endpoint of the authority.</summary>
    public const string Endpoint = "endpoint";

    /// <summary>
    /// The id of the enrollment the certificate came from, in the certificate Secret. It tells a code that was spent on this certificate from a new one.
    /// </summary>
    public const string Enrollment = "enrollment";

    /// <summary>
    /// The address the enrollment is expected to be for, in the enrollment Secret, written by whoever put the code there. A code for another address is not redeemed.
    /// </summary>
    public const string Tunnel = "tunnel";
}
