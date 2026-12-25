// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Watchdog.Contracts.Findings;

/// <summary>
/// A product found something wrong in its own domain that the cluster cannot see, such as a sensor that went silent or a pipeline that stopped. It has the shape of
/// <see cref="WatchdogFindingRaised"/> and adds what lets a control plane decide what to do without knowing the product: a <c>Kind</c> to match a policy on and a <c>Subject</c> to say
/// what it is about. It is published when a finding appears and again when its severity changes, never on every check, and it ends with <see cref="ProductFindingRecovered"/>.
/// </summary>
/// <param name="Product">The name of the product that found it.</param>
/// <param name="Key">The stable key of the finding. The same problem always has the same key.</param>
/// <param name="Kind">What kind of problem it is, in the product's own vocabulary and stable across releases, such as <c>sensor.silent</c> or <c>pipeline.stalled</c>.</param>
/// <param name="Subject">What it is about, such as the plant or sensor. It is an identifier, not a name of a person.</param>
/// <param name="Severity">How bad it is: <c>Information</c>, <c>Warning</c> or <c>Critical</c>.</param>
/// <param name="Summary">What was found, bounded in length. It holds no event content and no personal data.</param>
/// <param name="FirstSeen">When the finding was first seen, which is also when it was opened.</param>
[EventType]
[Public]
[Audience]
public record ProductFindingRaised(string Product, string Key, string Kind, string Subject, string Severity, string Summary, DateTimeOffset FirstSeen);
