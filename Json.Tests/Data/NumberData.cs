namespace Json.Tests.Data;

/// <summary>
/// data with a member for every fractional number type
/// </summary>
public class NumberData {

    /// <summary>
    /// decimal member
    /// </summary>
    public decimal Decimal { get; set; }

    /// <summary>
    /// nullable decimal member
    /// </summary>
    public decimal? NullableDecimal { get; set; }

    /// <summary>
    /// double member
    /// </summary>
    public double Double { get; set; }

    /// <summary>
    /// nullable double member
    /// </summary>
    public double? NullableDouble { get; set; }

    /// <summary>
    /// float member
    /// </summary>
    public float Single { get; set; }

    /// <summary>
    /// nullable float member
    /// </summary>
    public float? NullableSingle { get; set; }

    /// <summary>
    /// decimal array member
    /// </summary>
    public decimal[] Decimals { get; set; }
}
