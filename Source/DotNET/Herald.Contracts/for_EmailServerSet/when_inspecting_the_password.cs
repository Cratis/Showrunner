// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Reflection;
using Cratis.Chronicle.ProtectedValues;
using Cratis.Showrunner.Herald.Contracts.Operator;

namespace Cratis.Showrunner.Herald.Contracts.for_EmailServerSet;

public class when_inspecting_the_password : Specification
{
    PropertyInfo _password = null!;

    void Because() => _password = typeof(EmailServerSet).GetProperty(nameof(EmailServerSet.Password))!;

    [Fact] void should_protect_the_password() => Assert.True(Attribute.IsDefined(_password, typeof(EncryptedAttribute)));
    [Fact] void should_protect_nothing_else() => Assert.All(typeof(EmailServerSet).GetProperties().Where(property => property.Name != nameof(EmailServerSet.Password)), property => Assert.False(Attribute.IsDefined(property, typeof(EncryptedAttribute)), property.Name));
}
#endif
