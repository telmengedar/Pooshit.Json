using System.Runtime.Serialization;
using Pooshit.Reflection;

namespace Json.Tests.Data;

[ReflectType]
public class UnnamedDataMemberData {

    [DataMember]
    public string Value { get; set; }
}
