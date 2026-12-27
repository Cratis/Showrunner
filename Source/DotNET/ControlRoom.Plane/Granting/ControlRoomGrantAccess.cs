// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Queries.ModelBound;
using Cratis.Showrunner.ControlRoom.Plane.Authority;
using Cratis.Showrunner.ControlRoom.Plane.Events;

namespace Cratis.Showrunner.ControlRoom.Plane.Granting;

/// <summary>
/// One entry of the access history of a grant: the control plane's record of a request that ran under it, or was refused.
/// </summary>
/// <param name="Occurred">When.</param>
/// <param name="Person">The person the work was for.</param>
/// <param name="Actor">The agent acting, or empty.</param>
/// <param name="Session">The session.</param>
/// <param name="Operation">The operation.</param>
/// <param name="Target">What it acted on.</param>
/// <param name="Succeeded">Whether it ran.</param>
/// <param name="ErrorCode">The refusal, or empty.</param>
/// <param name="Bytes">The size of the answer.</param>
[ReadModel]
public record ControlRoomGrantAccess(DateTimeOffset Occurred, string Person, string Actor, string Session, string Operation, string Target, bool Succeeded, string ErrorCode, int Bytes)
{
    const int Newest = 200;

    /// <summary>
    /// Reads the newest entries of the access history of a grant, newest first.
    /// </summary>
    /// <param name="grantId">The grant.</param>
    /// <param name="eventStores">The <see cref="IControlRoomEventStores"/>.</param>
    /// <returns>The entries.</returns>
    [Authorize(Policy = ControlRoomPlane.Policy)]
    public static async Task<IEnumerable<ControlRoomGrantAccess>> ForGrant(string grantId, IControlRoomEventStores eventStores)
    {
        var eventStore = await eventStores.Get();
        var eventType = eventStore.EventTypes.GetEventTypeFor(typeof(ControlRoomAccessAudited));
        var events = await eventStore.EventLog.GetForEventSourceIdAndEventTypes(new EventSourceId(grantId), [eventType]);
        return events
            .Where(_ => _.Content is ControlRoomAccessAudited)
            .Select(_ => (Audited: (ControlRoomAccessAudited)_.Content, _.Context.Occurred))
            .OrderByDescending(_ => _.Occurred)
            .Take(Newest)
            .Select(_ => new ControlRoomGrantAccess(_.Occurred, _.Audited.Person, _.Audited.Actor, _.Audited.Session, _.Audited.Operation, _.Audited.Target, _.Audited.Succeeded, _.Audited.ErrorCode, _.Audited.Bytes));
    }
}
