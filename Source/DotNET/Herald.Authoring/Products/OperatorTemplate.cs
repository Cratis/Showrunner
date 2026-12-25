// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.Herald.Authoring.Products;

/// <summary>
/// A template the operator defined for a product.
/// </summary>
/// <param name="Environment">The environment the template is for.</param>
/// <param name="Kind">The kind of email.</param>
/// <param name="Language">The language, as a culture name.</param>
/// <param name="Subject">The subject.</param>
/// <param name="Preview">The preview text; empty for none.</param>
/// <param name="Body">The body.</param>
/// <param name="RequestId">The id of the decision, which a refusal by the product names.</param>
public record OperatorTemplate(string Environment, string Kind, string Language, string Subject, string Preview, string Body, string RequestId)
{
    /// <summary>
    /// Gets whether the template is the one of an environment, a kind and a language.
    /// </summary>
    /// <param name="environment">The environment.</param>
    /// <param name="kind">The kind of email.</param>
    /// <param name="language">The language.</param>
    /// <returns><see langword="true"/> when it is; otherwise <see langword="false"/>.</returns>
    public bool IsFor(string environment, string kind, string language) => Environment == environment && Kind == kind && Language == language;
}
