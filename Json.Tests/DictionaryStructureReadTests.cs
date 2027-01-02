using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Dynamic;
using Json.Tests.Data;
using NUnit.Framework;
using Pooshit.Json.Extensions;

namespace Json.Tests;

[TestFixture, Parallelizable]
public class DictionaryStructureReadTests {

    static object Structure(string json) {
        return Pooshit.Json.Json.Read(json);
    }

    [Test, Parallelizable]
    [TestCase(typeof(Dictionary<string, int>), "{\"a\":1,\"b\":2}", "{\"a\":1,\"b\":2}")]
    [TestCase(typeof(Dictionary<string, int>), "{}", "{}")]
    [TestCase(typeof(Dictionary<string, int>), "{\"a\":null}", "{\"a\":0}")]
    [TestCase(typeof(Dictionary<string, int?>), "{\"a\":null,\"b\":1}", "{\"a\":null,\"b\":1}")]
    [TestCase(typeof(Dictionary<int, string>), "{\"1\":\"x\"}", "{\"1\":\"x\"}")]
    [TestCase(typeof(Dictionary<DayOfWeek, int>), "{\"friday\":1}", "{\"Friday\":1}")]
    [TestCase(typeof(Dictionary<int, int>), "{\"1\":1,\"01\":2}", "{\"1\":2}")]
    [TestCase(typeof(SortedDictionary<string, int>), "{\"b\":2,\"a\":1}", "{\"a\":1,\"b\":2}")]
    [TestCase(typeof(Dictionary<string, object>), "{\"a\":1}", "{\"a\":1}")]
    [TestCase(typeof(Dictionary<string, Dictionary<string, int>>), "{\"a\":{\"b\":1},\"c\":null}", "{\"a\":{\"b\":1},\"c\":null}")]
    [TestCase(typeof(Dictionary<string, DictionaryHost>), "{\"a\":{\"counts\":{\"b\":1}}}", "{\"a\":{\"Counts\":{\"b\":1}}}")]
    [TestCase(typeof(Dictionary<string, string[]>), "{\"a\":[\"x\"],\"b\":[],\"c\":null}", "{\"a\":[\"x\"],\"b\":[],\"c\":null}")]
    [TestCase(typeof(Dictionary<string, int[][]>), "{\"a\":[[1,2],[3]]}", "{\"a\":[[1,2],[3]]}")]
    [TestCase(typeof(Dictionary<string, byte[]>), "{\"a\":\"AQID\"}", "{\"a\":[1,2,3]}")]
    [TestCase(typeof(Dictionary<string, int>[]), "[{\"a\":1},{\"b\":2}]", "[{\"a\":1},{\"b\":2}]")]
    [TestCase(typeof(DictionaryHost), "{\"counts\":{\"a\":1}}", "{\"Counts\":{\"a\":1}}")]
    [TestCase(typeof(DictionaryHost), "{\"numbered\":{\"1\":\"x\"}}", "{\"Numbered\":{\"1\":\"x\"}}")]
    [TestCase(typeof(DictionaryHost), "{\"children\":{\"a\":{\"counts\":{\"b\":1}}}}", "{\"Children\":{\"a\":{\"Counts\":{\"b\":1}}}}")]
    [TestCase(typeof(DictionaryHost), "{\"many\":[{\"a\":1}]}", "{\"Many\":[{\"a\":1}]}")]
    public void Read_DictionaryTarget_BothOverloadsReadSameEntries(Type type, string json, string expected) {
        object fromString = Pooshit.Json.Json.Read(type, json);
        object fromStructure = Pooshit.Json.Json.Read(type, Structure(json));

        Assert.That(Pooshit.Json.Json.WriteString(fromString), Is.EqualTo(expected));
        Assert.That(Pooshit.Json.Json.WriteString(fromStructure), Is.EqualTo(expected));
        Assert.That(fromStructure, Is.TypeOf(type));
    }

    [Test, Parallelizable]
    [TestCase(typeof(CountDictionary), "{\"a\":1}")]
    [TestCase(typeof(CountDictionary[]), "[{\"a\":1}]")]
    [TestCase(typeof(SortedDictionary<string, object>), "{\"a\":1}")]
    [TestCase(typeof(Hashtable), "{\"a\":1}")]
    public void Read_UnsupportedDictionaryTarget_BothOverloadsThrow(Type type, string json) {
        Assert.Throws<InvalidCastException>(() => Pooshit.Json.Json.Read(type, json));
        Assert.Throws<InvalidCastException>(() => Pooshit.Json.Json.Read(type, Structure(json)));
    }

    [Test, Parallelizable]
    public void Read_DictionaryKeyNotConvertible_BothOverloadsThrow() {
        const string json = "{\"x\":\"y\"}";

        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read<Dictionary<int, string>>(json));
        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read<Dictionary<int, string>>(Structure(json)));
    }

    [Test, Parallelizable]
    public void Read_DictionaryValueNotConvertibleFromStructure_UsesErrorHandler() {
        Dictionary<string, int> result = Pooshit.Json.Json.Read<Dictionary<string, int>>(Structure("{\"a\":\"x\",\"b\":2}"), (_, _, _) => -1);

        Assert.That(result, Is.EqualTo(new Dictionary<string, int> { ["a"] = -1, ["b"] = 2 }));
    }

    [Test, Parallelizable]
    public void Read_ArrayValueElementNotConvertibleFromStructure_UsesErrorHandler() {
        Dictionary<string, int[]> result = Pooshit.Json.Json.Read<Dictionary<string, int[]>>(Structure("{\"a\":[\"x\",2]}"), (_, _, _) => -1);

        Assert.That(result["a"], Is.EqualTo(new[] { -1, 2 }));
    }

    [Test, Parallelizable]
    public void Read_ObjectValueForArrayType_BothOverloadsThrow() {
        const string json = "{\"a\":{\"b\":1}}";

        Assert.Throws<MissingMethodException>(() => Pooshit.Json.Json.Read<Dictionary<string, object[]>>(json));
        Assert.Throws<MissingMethodException>(() => Pooshit.Json.Json.Read<Dictionary<string, object[]>>(Structure(json)));
    }

    [Test, Parallelizable]
    public void Read_ListValueInStructure_ReadsArrayValue() {
        Dictionary<string, object> structure = new() { ["a"] = new List<int> { 1, 2 } };

        Dictionary<string, int[]> result = Pooshit.Json.Json.Read<Dictionary<string, int[]>>(structure);

        Assert.That(result["a"], Is.EqualTo(new[] { 1, 2 }));
    }

    static IDictionary<string, object> Source(string kind) {
        IDictionary<string, object> source = kind switch {
            "Expando" => new ExpandoObject(),
            "Sorted" => new SortedDictionary<string, object>(),
            "Concurrent" => new ConcurrentDictionary<string, object>(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        source["a"] = 1;
        return source;
    }

    static Dictionary<string, object> Expected() {
        return new() { ["a"] = 1 };
    }

    [Test, Parallelizable]
    public void Read_ForeignSourceAsRoot_ReadsEntries([Values("Expando", "Sorted", "Concurrent")] string kind) {
        Dictionary<string, object> result = Pooshit.Json.Json.Read<Dictionary<string, object>>(Source(kind));

        Assert.That(result, Is.EqualTo(Expected()));
    }

    [Test, Parallelizable]
    public void Read_ForeignSourceAsProperty_ReadsEntries([Values("Expando", "Sorted", "Concurrent")] string kind) {
        Dictionary<string, object> structure = new() { ["loose"] = Source(kind) };

        DictionaryHost result = Pooshit.Json.Json.Read<DictionaryHost>(structure);

        Assert.That(result.Loose, Is.EqualTo(Expected()));
    }

    [Test, Parallelizable]
    public void Read_ForeignSourceAsArrayElement_ReadsEntries([Values("Expando", "Sorted", "Concurrent")] string kind) {
        object[] structure = { Source(kind) };

        Dictionary<string, object>[] result = Pooshit.Json.Json.Read<Dictionary<string, object>[]>(structure);

        Assert.That(result, Has.Length.EqualTo(1));
        Assert.That(result[0], Is.EqualTo(Expected()));
    }

    [Test, Parallelizable]
    public void Read_ForeignSourceAsDictionaryValue_ReadsEntries([Values("Expando", "Sorted", "Concurrent")] string kind) {
        Dictionary<string, object> structure = new() { ["x"] = Source(kind) };

        Dictionary<string, Dictionary<string, object>> result = Pooshit.Json.Json.Read<Dictionary<string, Dictionary<string, object>>>(structure);

        Assert.That(result["x"], Is.EqualTo(Expected()));
    }

    [Test, Parallelizable]
    public void ReadType_ForeignSource_ReadsEntries([Values("Expando", "Sorted", "Concurrent")] string kind) {
        object result = Source(kind).ReadType(typeof(Dictionary<string, object>));

        Assert.That(result, Is.EqualTo(Expected()));
    }

    [Test, Parallelizable]
    public void Read_ExpandoSourceIntoNonGenericDictionary_ReadsEntries() {
        IDictionary result = Pooshit.Json.Json.Read<IDictionary>(Source("Expando"));

        Assert.That(result, Is.EqualTo(Expected()));
    }
}
