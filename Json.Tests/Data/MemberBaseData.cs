using System.Runtime.Serialization;

namespace Json.Tests.Data;

public class MemberBaseData {

    [DataMember(Name = "base_id")]
    public long Id { get; set; } = 1;

    public virtual string Title { get; set; } = "base";

    public string Code { get; set; } = "c";
}
