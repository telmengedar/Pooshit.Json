namespace Json.Tests.Data;

public class NullArrayData {
    public string[] Tags { get; set; } = ["initial"];
    public int[] Numbers { get; set; } = [1];
    public byte[] Bytes { get; set; } = [1];
    public TestData[] Elements { get; set; } = [new()];
    public string[][] Nested { get; set; } = [["initial"]];
}
