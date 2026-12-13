// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// A shared key AuthProxy signs forwarded identity with and the application verifies it with. The secret never leaves a Secret.
/// </summary>
/// <param name="KeyId">The id of the key, which both sides name it by.</param>
/// <param name="SecretBase64">The 32 random bytes of the key, standard base64.</param>
public record ForwardedIdentityKey(string KeyId, string SecretBase64);
