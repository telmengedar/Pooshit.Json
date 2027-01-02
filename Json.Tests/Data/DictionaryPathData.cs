using System.Collections.Generic;

namespace Json.Tests.Data;

/// <summary>
/// dictionaries followed by a member which can fail
/// </summary>
public class DictionaryPathData {

    /// <summary>
    /// typed dictionary
    /// </summary>
    public Dictionary<string, int> Counts { get; set; }

    /// <summary>
    /// untyped dictionary
    /// </summary>
    public Dictionary<string, object> Bag { get; set; }

    /// <summary>
    /// nested object
    /// </summary>
    public PathData Child { get; set; }

    /// <summary>
    /// single number
    /// </summary>
    public int Count { get; set; }
}
