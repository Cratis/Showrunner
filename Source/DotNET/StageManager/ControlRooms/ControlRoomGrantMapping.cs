// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms;

/// <summary>
/// Moves a grant between the resource an environment keeps and the record the rest of the code works with.
/// </summary>
public static class ControlRoomGrantMapping
{
    /// <summary>
    /// Reads a grant resource.
    /// </summary>
    /// <param name="resource">The resource.</param>
    /// <returns>The record.</returns>
    public static ControlRoomGrantRecord ToRecord(ControlRoomGrantResource resource)
    {
        var spec = resource.Spec;
        var definition = new ControlRoomGrantDefinition(
            resource.Metadata.Name,
            spec.Audience,
            spec.HolderKind,
            spec.HolderId,
            spec.Actor,
            spec.OnBehalfOf,
            [.. spec.Capabilities.Select(_ => new ControlRoomGrantedCapability(_.Name, _.Target, ReadLimits(_.Limits)))],
            spec.NotAfter,
            spec.IssuedAt,
            spec.IssuedBy,
            spec.ApprovedBy,
            spec.Reason);
        var status = resource.Status;
        return new(definition, string.IsNullOrEmpty(status?.State) ? ControlRoomGrantKinds.Active : status.State, status?.WriteRevoked ?? false, status?.LastUsed);
    }

    /// <summary>
    /// Fills a grant resource from a grant the control plane signed.
    /// </summary>
    /// <param name="resource">The resource.</param>
    /// <param name="controlRoom">The name of the control room.</param>
    /// <param name="definition">The grant.</param>
    /// <param name="signature">The signed text.</param>
    public static void Fill(ControlRoomGrantResource resource, string controlRoom, ControlRoomGrantDefinition definition, string signature)
    {
        resource.Spec = new()
        {
            ControlRoomRef = controlRoom,
            HolderKind = definition.HolderKind,
            HolderId = definition.HolderId,
            Actor = definition.Actor,
            OnBehalfOf = definition.OnBehalfOf,
            Capabilities = [.. definition.Capabilities.Select(_ => new ControlRoomGrantedCapabilitySpec { Name = _.Name, Target = _.Target, Limits = _.Limits is null ? string.Empty : JsonSerializer.Serialize(_.Limits, ControlRoomJson.Options) })],
            NotAfter = definition.NotAfter,
            IssuedAt = definition.IssuedAt,
            IssuedBy = definition.IssuedBy,
            ApprovedBy = definition.ApprovedBy,
            Reason = definition.Reason,
            Audience = definition.Audience,
            Signature = signature
        };
    }

    /// <summary>
    /// Makes the report of a grant's state that goes up the tunnel.
    /// </summary>
    /// <param name="record">The record.</param>
    /// <param name="by">What caused the state.</param>
    /// <param name="withDefinition">Whether to carry the grant itself.</param>
    /// <returns>The <see cref="ControlRoomGrantState"/>.</returns>
    public static ControlRoomGrantState ToState(ControlRoomGrantRecord record, string by, bool withDefinition = true) =>
        new(record.Definition.Id, record.State, record.WriteRevoked, by, record.LastUsed, withDefinition ? record.Definition : null);

    static ControlRoomGrantLimits? ReadLimits(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ControlRoomGrantLimits>(json, ControlRoomJson.Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
