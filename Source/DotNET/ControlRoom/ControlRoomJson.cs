// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Showrunner.ControlRoom;

/// <summary>
/// The JSON of what the tunnel carries in <see cref="TunnelFrame.Payload"/>.
/// </summary>
public static class ControlRoomJson
{
    /// <summary>
    /// Gets the options every payload is written and read with.
    /// </summary>
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Writes a payload.
    /// </summary>
    /// <typeparam name="T">The type of the payload.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>The bytes for <see cref="TunnelFrame.Payload"/>.</returns>
    public static byte[] Write<T>(T value) => JsonSerializer.SerializeToUtf8Bytes(value, Options);

    /// <summary>
    /// Writes a payload as text, which is how a consumer that works in JSON text passes a request.
    /// </summary>
    /// <typeparam name="T">The type of the payload.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>The JSON.</returns>
    public static string ToText<T>(T value) => JsonSerializer.Serialize(value, Options);

    /// <summary>
    /// Reads a payload, or nothing when it is not one.
    /// </summary>
    /// <typeparam name="T">The type of the payload.</typeparam>
    /// <param name="payload">The bytes of <see cref="TunnelFrame.Payload"/>.</param>
    /// <returns>The value, or null.</returns>
    public static T? Read<T>(byte[] payload)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(payload, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
