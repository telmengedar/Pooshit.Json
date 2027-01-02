using System.Collections.Generic;

namespace Json.Tests.Data;

public class DictionaryHost {
    public Dictionary<string, int> Counts { get; set; }
    public Dictionary<int, string> Numbered { get; set; }
    public Dictionary<string, DictionaryHost> Children { get; set; }
    public Dictionary<string, int>[] Many { get; set; }
    public Dictionary<string, object> Loose { get; set; }
}
