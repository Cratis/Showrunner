// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// The shared-instance specification runner - the spec class constructed once per class, Establish/Because run once,
// every [Fact] asserting against that one execution, Destroy after the last fact - is registered by the
// Cratis.Specifications.XUnit package itself (it adds the Xunit.TestFramework assembly attribute), so this file declares
// nothing more. It stays so the spec projects that link it keep a single place to say how specs are run.
