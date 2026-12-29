using System.Runtime.Serialization;
using Pooshit.Reflection;

namespace Json.Tests.Data;

[ReflectType]
public class SharedDataMemberNameData {

    [DataMember(Name = "shared")]
    public string First { get; set; }

    [DataMember(Name = "shared")]
    public string Second { get; set; }
}
