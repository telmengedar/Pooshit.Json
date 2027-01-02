using System;
using Pooshit.Reflection;

namespace Json.Tests.Data;

/// <summary>
/// data whose setter rejects every value, read with a generated model
/// </summary>
[ReflectType]
public class GeneratedThrowingSetterData {

    /// <summary>
    /// rejected number
    /// </summary>
    public int Value {
        get => 0;
        set => throw new ArgumentException("rejected by setter");
    }
}
