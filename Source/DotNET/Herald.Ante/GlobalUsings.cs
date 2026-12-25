// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

global using Ante.Contracts.Invitations;
global using Cratis.Chronicle.Events;
global using Cratis.Chronicle.Reactors;
global using Cratis.Showrunner.Herald.Sending;

// The spec usings below are compiled into Debug builds only.
#if DEBUG
global using Cratis.Specifications;
global using NSubstitute;
global using Xunit;
#endif
