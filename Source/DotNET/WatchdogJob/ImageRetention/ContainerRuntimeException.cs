// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// Thrown when the container runtime does not answer a call as it should.
/// </summary>
/// <param name="message">What went wrong.</param>
public sealed class ContainerRuntimeException(string message) : Exception(message);
