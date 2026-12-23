using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Json.Tests;

[TestFixture, Parallelizable]
public class StringEscapeTests {

    static Stream StreamOf(string json) => new MemoryStream(Encoding.UTF8.GetBytes(json));

    [TestCase(@"\b", "\b")]
    [TestCase(@"\f", "\f")]
    [TestCase(@"\t", "\t")]
    [TestCase(@"\r", "\r")]
    [TestCase(@"\n", "\n")]
    [TestCase(@"\""", "\"")]
    [TestCase(@"\\", "\\")]
    [TestCase(@"\/", "/")]
    [TestCase(@"\u000c", "\f")]
    [Parallelizable]
    public void Read_EscapeInValue_ReturnsEscapedCharacter(string escape, string expected) {
        string json = $"\"a{escape}z\"";

        Assert.That(Pooshit.Json.Json.Read<string>(json), Is.EqualTo($"a{expected}z"));
        Assert.That(Pooshit.Json.Json.Read<string>(StreamOf(json)), Is.EqualTo($"a{expected}z"));
    }

    [TestCase(@"\b", "\b")]
    [TestCase(@"\f", "\f")]
    [TestCase(@"\t", "\t")]
    [TestCase(@"\r", "\r")]
    [TestCase(@"\n", "\n")]
    [TestCase(@"\""", "\"")]
    [TestCase(@"\\", "\\")]
    [TestCase(@"\/", "/")]
    [TestCase(@"\u000c", "\f")]
    [Parallelizable]
    public async Task ReadAsync_EscapeInValue_ReturnsEscapedCharacter(string escape, string expected) {
        string json = $"\"a{escape}z\"";

        Assert.That(await Pooshit.Json.Json.ReadAsync<string>(json), Is.EqualTo($"a{expected}z"));
        Assert.That(await Pooshit.Json.Json.ReadAsync<string>(StreamOf(json)), Is.EqualTo($"a{expected}z"));
    }

    [TestCase(@"\b", "\b")]
    [TestCase(@"\f", "\f")]
    [Parallelizable]
    public void Read_EscapeInKey_ReturnsEscapedCharacter(string escape, string expected) {
        string json = $"{{\"a{escape}z\":\"x\"}}";

        Dictionary<string, object> untyped = Pooshit.Json.Json.Read<Dictionary<string, object>>(json);
        Dictionary<string, string> typed = Pooshit.Json.Json.Read<Dictionary<string, string>>(json);

        Assert.That(untyped.Keys, Is.EqualTo(new[] { $"a{expected}z" }));
        Assert.That(typed.Keys, Is.EqualTo(new[] { $"a{expected}z" }));
    }

    [TestCase(@"\b", "\b")]
    [TestCase(@"\f", "\f")]
    [Parallelizable]
    public async Task ReadAsync_EscapeInKey_ReturnsEscapedCharacter(string escape, string expected) {
        string json = $"{{\"a{escape}z\":\"x\"}}";

        Dictionary<string, object> untyped = await Pooshit.Json.Json.ReadAsync<Dictionary<string, object>>(json);
        Dictionary<string, string> typed = await Pooshit.Json.Json.ReadAsync<Dictionary<string, string>>(json);

        Assert.That(untyped.Keys, Is.EqualTo(new[] { $"a{expected}z" }));
        Assert.That(typed.Keys, Is.EqualTo(new[] { $"a{expected}z" }));
    }
}
