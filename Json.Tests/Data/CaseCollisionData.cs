using Pooshit.Reflection;

namespace Json.Tests.Data;

[ReflectType]
public class CaseCollisionData {

    public string Value { get; set; }

    public string VALUE { get; set; }
}
