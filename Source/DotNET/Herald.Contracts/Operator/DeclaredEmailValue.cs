// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Contracts.Operator;

/// <summary>
/// Describes a value an email kind accepts.
/// </summary>
/// <param name="Name">The name of the value, such as <c>invitation.link</c>.</param>
/// <param name="Required">Whether an email of the kind can not be sent without it.</param>
public record DeclaredEmailValue(string Name, bool Required);
