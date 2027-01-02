using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Json.Tests.Data;
using NUnit.Framework;
using Pooshit.Json;
using Pooshit.Json.Writer;

namespace Json.Tests;

[TestFixture, Parallelizable]
public class WriterParityTests {

    static IEnumerable<TestCaseData> Shapes() {
        (string, Func<object>)[] shapes = [
            ("DataMember", () => new DataWithDataMember { Value = 5, Label = "l" }),
            ("ReflectedDataMember", () => new SnakeData { OverTheTop = 5 }),
            ("JsonWriteDataMember", () => new JsonWriteDataMemberIdData { Job = "Dev" }),
            ("Inherited", () => new DerivedMemberData()),
            ("ReflectedInherited", () => new ReflectedDerivedMemberData()),
            ("ReflectedPrivateGetter", () => new ReflectedPrivateGetterData()),
            ("PrivateSetter", () => new PlainPrivateSetIdData(1) { Job = "Dev" }),
            ("ReflectedPrivateSetter", () => new PrivateSetIdData(1) { Job = "Dev" }),
            ("JsonWritePrivateSetter", () => new JsonWritePrivateSetIdData(1) { Job = "Dev" }),
            ("SetOnly", () => new SetOnlyIdData { Job = "Dev", Id = 1 }),
            ("IgnoreDataMember", () => new JsonWriteIgnoredIdData { Job = "Dev" }),
            ("Indexer", () => new PlainDataWithJsonWriteGetOnlyIndexer { Job = "Dev" }),
            ("ReflectedOverride", () => new JsonWriteOverrideDerivedData { Job = "Dev" }),
            ("NullProperty", () => new DataWithDataMember()),
            ("Nested", () => new object[] {
                new Dictionary<string, object> { ["Outer"] = new[] { new ReflectedDerivedMemberData() } }
            })
        ];

        foreach ((string name, Func<object> create) in shapes) {
            yield return new TestCaseData(create, JsonOptions.Default).SetArgDisplayNames(name, "Default");
            yield return new TestCaseData(create, JsonOptions.Camel).SetArgDisplayNames(name, "Camel");
            yield return new TestCaseData(create, new JsonOptions()).SetArgDisplayNames(name, "Unset");
        }
    }

    static string WriteToStream(object data, JsonOptions options) {
        MemoryStream buffer = new();
        using (JsonStreamWriter writer = new(buffer, options))
            writer.WriteValue(data);
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    static async Task<string> WriteToStreamAsync(object data, JsonOptions options) {
        MemoryStream buffer = new();
        await using (JsonStreamWriter writer = new(buffer, options))
            await writer.WriteValueAsync(data);
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    [TestCaseSource(nameof(Shapes)), Parallelizable]
    [Description("DiVoid #8466: the stream writer emits the same members, names and order as the json writer.")]
    public void WriteValue_ObjectShape_MatchesJsonWriter(Func<object> create, JsonOptions options) {
        string expected = Pooshit.Json.Json.WriteString(create(), options);

        string data = WriteToStream(create(), options);

        Assert.That(data, Is.EqualTo(expected));
    }

    [TestCaseSource(nameof(Shapes)), Parallelizable]
    [Description("DiVoid #8466: the async stream writer emits the same members, names and order as the json writer.")]
    public async Task WriteValueAsync_ObjectShape_MatchesJsonWriter(Func<object> create, JsonOptions options) {
        string expected = Pooshit.Json.Json.WriteString(create(), options);

        string data = await WriteToStreamAsync(create(), options);

        Assert.That(data, Is.EqualTo(expected));
    }

    [Test, Parallelizable]
    public void WriteValue_NestedDataMember_WritesDeclaredName() {
        object graph = new object[] {
            new Dictionary<string, object> { ["Entry"] = new DataWithDataMember { Value = 5, Label = "l" } }
        };

        string data = WriteToStream(graph, JsonOptions.Camel);

        Assert.That(data, Is.EqualTo("[{\"Entry\":{\"x\":5,\"label\":\"l\"}}]"));
    }

    [Test, Parallelizable]
    public async Task WriteValueAsync_NestedDataMember_WritesDeclaredName() {
        object graph = new object[] {
            new Dictionary<string, object> { ["Entry"] = new DataWithDataMember { Value = 5, Label = "l" } }
        };

        string data = await WriteToStreamAsync(graph, JsonOptions.Camel);

        Assert.That(data, Is.EqualTo("[{\"Entry\":{\"x\":5,\"label\":\"l\"}}]"));
    }

    [Test, Parallelizable]
    public void WriteValue_UnsetNamingStrategy_WritesPropertyNames() {
        string data = WriteToStream(new DataWithDataMember { Value = 5, Label = "l" }, new JsonOptions());

        Assert.That(data, Is.EqualTo("{\"x\":5,\"Label\":\"l\"}"));
    }

    [Test, Parallelizable]
    public void WriteValue_DeclaredNameUnderCamelCase_KeepsDeclaredCasing() {
        string data = WriteToStream(new CapitalNameData { Value = 5 }, JsonOptions.Camel);

        Assert.That(data, Is.EqualTo("{\"Declared\":5}"));
    }

    [Test, Parallelizable]
    public void WriteValue_NullPropertyWithNullsIncluded_WritesNull() {
        string data = WriteToStream(new DataWithDataMember(), new JsonOptions());

        Assert.That(data, Is.EqualTo("{\"x\":0,\"Label\":null}"));
    }
}
