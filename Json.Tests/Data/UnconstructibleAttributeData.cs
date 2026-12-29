namespace Json.Tests.Data;

public class UnconstructibleAttributeData {

    public string First { get; set; }

    [Unconstructible]
    public string Second { get; set; }
}
