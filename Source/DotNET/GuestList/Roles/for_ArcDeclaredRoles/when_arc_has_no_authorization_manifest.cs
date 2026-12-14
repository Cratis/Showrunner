// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
namespace Cratis.Showrunner.GuestList.Roles.for_ArcDeclaredRoles;

public class when_arc_has_no_authorization_manifest : Specification
{
    RoleDeclarations _result;

    void Because() => _result = new ArcDeclaredRoles(Substitute.For<IServiceProvider>()).Current;

    [Fact] void should_declare_nothing() => _result.IsEmpty.ShouldBeTrue();
}
#endif
