using System;

namespace Json.Tests.Data;

/// <summary>
/// data whose constructor always fails
/// </summary>
public class ThrowingConstructorData {

    /// <summary>
    /// creates a new <see cref="ThrowingConstructorData"/>
    /// </summary>
    public ThrowingConstructorData() {
        throw new ArgumentException("rejected by constructor");
    }
}
