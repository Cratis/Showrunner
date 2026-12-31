// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Showrunner.StageManager.Performances;

/// <summary>
/// A confidential setting of an application: the environment variable it is given in and the Secret key the value is read from.
/// </summary>
public class ApplicationSecretSetting
{
    /// <summary>
    /// Gets or sets the name of the environment variable.
    /// </summary>
    [Required]
    [Description("The name of the environment variable, such as Cratis__MongoDB__Server.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Secret key the value is read from.
    /// </summary>
    [Required]
    [Description("The Secret and the key in it that hold the value.")]
    public SecretKeyReference SecretRef { get; set; } = new();
}
