using Pooshit.Reflection;

namespace Json.Tests.Data;

[ReflectType]
public class ReflectedDerivedMemberData : MemberBaseData {

    public override string Title { get; set; } = "derived";

    public new int Code { get; set; } = 2;

    public string Own { get; set; } = "own";
}
