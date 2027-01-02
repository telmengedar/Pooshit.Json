using Pooshit.Reflection;

namespace Json.Tests.Data;

[ReflectType]
public class ReflectedPrivateGetterData {

    public string Secret { private get; set; } = "s";

    public string Job { get; set; } = "Dev";
}
