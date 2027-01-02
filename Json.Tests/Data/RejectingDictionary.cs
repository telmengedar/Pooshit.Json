using System;
using System.Collections;
using System.Collections.Generic;

namespace Json.Tests.Data;

/// <summary>
/// dictionary of a consumer which rejects every entry
/// </summary>
public class RejectingDictionary<TKey, TValue> : Dictionary<TKey, TValue>, IDictionary {

    object IDictionary.this[object key] {
        get => null;
        set => throw new ArgumentException("rejected by dictionary");
    }
}
