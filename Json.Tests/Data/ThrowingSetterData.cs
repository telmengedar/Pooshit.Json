using System;

namespace Json.Tests.Data;

/// <summary>
/// data whose setter rejects every value, read with a reflection model
/// </summary>
public class ThrowingSetterData {

    /// <summary>
    /// rejected number
    /// </summary>
    public int Value {
        get => 0;
        set => throw new ArgumentException("rejected by setter");
    }
}
