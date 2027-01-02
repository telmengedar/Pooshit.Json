namespace Json.Tests.Data;

/// <summary>
/// holds one value of a chosen type
/// </summary>
public class ValueHolder<T> {

    /// <summary>
    /// held value
    /// </summary>
    public T Value { get; set; }
}
