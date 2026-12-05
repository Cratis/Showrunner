// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.BoxOffice.Catalog;

/// <summary>
/// Represents the options of the catalog: who the published offers are for.
/// </summary>
public class CatalogOptions
{
    /// <summary>
    /// Gets or sets the audience of the product the catalog sells. Required: every offer the catalog publishes is addressed to
    /// it, and the product receives only what is addressed to it (<c>BoxOfficeOptions.ProductAudience</c>). Set it with
    /// <c>services.Configure&lt;CatalogOptions&gt;(options =&gt; options.ProductAudience = "studio")</c>.
    /// </summary>
    public string ProductAudience { get; set; } = string.Empty;
}
