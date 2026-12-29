using System.Runtime.Serialization;
using Pooshit.Reflection;

namespace Json.Tests.Data;

[ReflectType]
public class NameCollisionData {

    [DataMember(Name = "second")]
    public string First { get; set; }

    public string Second { get; set; }

    public string Third { get; set; }

    [DataMember(Name = "third")]
    public string Fourth { get; set; }
}
