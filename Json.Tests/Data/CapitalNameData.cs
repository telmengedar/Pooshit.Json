using System.Runtime.Serialization;

namespace Json.Tests.Data;

public class CapitalNameData {
    [DataMember(Name = "Declared")]
    public int Value { get; set; }
}
