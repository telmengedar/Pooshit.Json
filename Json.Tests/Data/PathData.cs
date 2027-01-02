namespace Json.Tests.Data;

/// <summary>
/// nestable data used to observe the path of a read failure
/// </summary>
public class PathData {

    /// <summary>
    /// nested items
    /// </summary>
    public PathData[] Xs { get; set; }

    /// <summary>
    /// nested object
    /// </summary>
    public PathData Child { get; set; }

    /// <summary>
    /// numbers
    /// </summary>
    public int[] Ns { get; set; }

    /// <summary>
    /// single number
    /// </summary>
    public int Count { get; set; }
}
