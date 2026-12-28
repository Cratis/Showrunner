// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using Cratis.Showrunner.ControlRoom;

namespace Cratis.Showrunner.StageManager.ControlRooms.for_ControlRoomMongoLimits;

public class when_checking_a_write : Specification
{
    ControlRoomGrantLimits _limits;
    string _allowed;
    string _otherCollection;
    string _tooMany;
    string _delete;
    string _deleteNamed;
    string _defaults;

    void Because()
    {
        _limits = new(Operations: ["update"], Collections: ["shop.orders"], MaximumDocuments: 20);
        _allowed = ControlRoomMongoLimits.Check(_limits, "update", "shop.orders", 5);
        _otherCollection = ControlRoomMongoLimits.Check(_limits, "update", "shop.customers", 5);
        _tooMany = ControlRoomMongoLimits.Check(_limits, "update", "shop.orders", 21);
        _delete = ControlRoomMongoLimits.Check(_limits, "delete", "shop.orders", 1);
        _deleteNamed = ControlRoomMongoLimits.Check(new ControlRoomGrantLimits(Operations: ["update", "delete"]), "delete", "shop.orders", 1);
        _defaults = ControlRoomMongoLimits.Check(null, "delete", "shop.orders", 1);
    }

    [Fact] void should_allow_a_write_inside_the_limits() => _allowed.ShouldEqual(string.Empty);
    [Fact] void should_refuse_a_collection_the_grant_does_not_name() => _otherCollection.ShouldEqual(ControlRoomErrors.TargetNotGranted);
    [Fact] void should_refuse_more_documents_than_the_limit() => _tooMany.ShouldEqual(ControlRoomErrors.LimitExceeded);
    [Fact] void should_refuse_a_delete_that_is_not_named() => _delete.ShouldEqual(ControlRoomErrors.LimitExceeded);
    [Fact] void should_allow_a_delete_that_is_named() => _deleteNamed.ShouldEqual(string.Empty);
    [Fact] void should_not_delete_by_default() => _defaults.ShouldEqual(ControlRoomErrors.LimitExceeded);
}
#endif
