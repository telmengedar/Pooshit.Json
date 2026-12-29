using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Json.Tests.Data;
using NUnit.Framework;
using Pooshit.Json;
using Pooshit.Json.Reader;

namespace Json.Tests;

[TestFixture, Parallelizable, Timeout(10000)]
public class DocumentCompletenessTests {

    static MemoryStream ToStream(string json) {
        return new(Encoding.UTF8.GetBytes(json));
    }

    static void AssertEveryReadThrows(Type type, string json, string message = null) {
        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read(type, json), message);
        Assert.ThrowsAsync<FormatException>(() => Pooshit.Json.Json.ReadAsync(type, json), message);
        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read(type, ToStream(json)), message);
        Assert.ThrowsAsync<FormatException>(() => Pooshit.Json.Json.ReadAsync(type, ToStream(json)), message);
    }

    static async Task<object[]> ReadEveryWay(Type type, string json) {
        return [
                   Pooshit.Json.Json.Read(type, json),
                   await Pooshit.Json.Json.ReadAsync(type, json),
                   Pooshit.Json.Json.Read(type, ToStream(json)),
                   await Pooshit.Json.Json.ReadAsync(type, ToStream(json))
               ];
    }

    [TestCase("[{\"field\":\"a\"}")]
    [TestCase("{\"a\":1")]
    [TestCase("[1,2")]
    [TestCase("[[1],[2]")]
    [TestCase("{\"a\":{\"b\":1}")]
    [TestCase("[1,")]
    [TestCase("{\"a\":")]
    [TestCase("[{\"field\":")]
    [TestCase("[")]
    [TestCase("\"abc")]
    [TestCase("[{\"field\":\"a")]
    [TestCase("\"a\\")]
    [TestCase("[\"\\u12")]
    [TestCase("[\"\\u0041\\u00")]
    [TestCase("\"\\u004\0\"")]
    [TestCase("\"\\u41\0\0\"")]
    [TestCase("\"a\0b\"")]
    [TestCase("1.")]
    [TestCase("-12.")]
    [Parallelizable]
    public void Read_CutOffDocument_ThrowsFormatException(string json) {
        AssertEveryReadThrows(typeof(object), json);
    }

    [Test, Parallelizable]
    public void Read_BareObjectKey_ThrowsFormatException([Values(typeof(object), typeof(TestData), typeof(Dictionary<string, int>), typeof(Dictionary<int, int>))] Type type,
                                                         [Values("{1 :2}", "{1 : 2}", "{\"1\":1,2 :3}", "{true :1}", "{NaN :1}", "{null :1}", "{null")] string json) {
        AssertEveryReadThrows(type, json);
    }

    [Test, Parallelizable]
    public void Read_ObjectOrArrayAsKey_ThrowsFormatException([Values(typeof(object), typeof(TestData), typeof(Dictionary<string, object>), typeof(Dictionary<int, int>))] Type type,
                                                              [Values("{{}:1}", "{ {\"a\":1}:1}", "{{", "{{}", "{[]:1}", "{[", "{\"1\":1,{}:2}", "{\"1\":1,{", "{\"1\":1,[")] string json) {
        AssertEveryReadThrows(type, json);
    }

    [TestCase("{}", 0)]
    [TestCase("{\"a\":1,}", 1)]
    [Parallelizable]
    public async Task Read_ClosedTypedDictionary_ReturnsEntries(string json, int count) {
        object[] results = await ReadEveryWay(typeof(Dictionary<string, int>), json);

        Assert.That(results, Has.All.Count.EqualTo(count));
    }

    [Test, Parallelizable]
    public async Task Read_EveryPrefixOfDocument_ThrowsFormatException() {
        const string Document = "{\"a\":[1,-2.5,true,null,[]],\"b\": {\"c\":\"x\\\"\\\\y\\u0041\\n\"},\"d\" :false,\"e\":{},\"f\":12}";

        object[] complete = await ReadEveryWay(typeof(object), Document);

        Assert.That(complete, Has.All.InstanceOf<Dictionary<string, object>>());
        for (int length = 1; length < Document.Length; ++length)
            AssertEveryReadThrows(typeof(object), Document.Substring(0, length), $"prefix of length {length}");
    }

    [TestCase("[}")]
    [TestCase("[1}")]
    [TestCase("{]")]
    [TestCase("{\"a\":1]")]
    [TestCase("{\"a\":1,]")]
    [TestCase("{\"a\":[1}]")]
    [TestCase("[1,}")]
    [TestCase("[1}]")]
    [TestCase("[1}2]")]
    [TestCase("[\"a\"}]")]
    [TestCase("[[1}]]")]
    [TestCase("{\"a\":1]}")]
    [TestCase("{\"a\":\"x\"]}")]
    [TestCase("{\"a\":1]\"b\":2}")]
    [TestCase("{\"a\":}")]
    [TestCase("{\"a\":]")]
    [TestCase("]")]
    [TestCase("}")]
    [Parallelizable]
    public void Read_MismatchedCloser_ThrowsFormatException(string json) {
        AssertEveryReadThrows(typeof(object), json);
    }

    [TestCase("{}x")]
    [TestCase("[{\"field\":\"a\"}]]")]
    [TestCase("[{\"field\":\"a\"}]trailing")]
    [TestCase("[{\"field\":\"a\"}] x")]
    [TestCase("[{\"field\":\"a\"}][{\"field\":\"b\"}]")]
    [TestCase("{}{}")]
    [TestCase("{}\n{}")]
    [TestCase("{},")]
    [TestCase("1,")]
    [TestCase("5}")]
    [TestCase("5]")]
    [TestCase("\"a\"x")]
    [TestCase("{}// c")]
    [TestCase("{}\0x")]
    [TestCase("{}\0\0 x")]
    [TestCase("1\0x")]
    [TestCase("\0x")]
    [Parallelizable]
    public void Read_TrailingContent_ThrowsFormatException(string json) {
        AssertEveryReadThrows(typeof(object), json);
    }

    [TestCase("[\"a\";\"b\"]")]
    [TestCase("[[1]:[2]]")]
    [TestCase("[\"a\"12,3]")]
    [TestCase("{\"a\":1;\"b\":2}")]
    [TestCase("{\"a\";1}")]
    [TestCase("1 2")]
    [TestCase("[1 2]")]
    [TestCase("[1 000]")]
    [TestCase("- 1")]
    [TestCase("tr ue")]
    [Parallelizable]
    public void Read_WrongSeparator_ThrowsFormatException(string json) {
        AssertEveryReadThrows(typeof(object), json);
    }

    [TestCase(typeof(TestData), "{\"long\":")]
    [TestCase(typeof(TestData), "{\"long\":1")]
    [TestCase(typeof(TestData), "{\"childTestData\":{\"string\":\"a\"}")]
    [TestCase(typeof(TestData), "{\"unknown\":{\"a\":[1,")]
    [TestCase(typeof(TestData), "{\"unknown\":")]
    [TestCase(typeof(TestData[]), "[{\"long\":1}")]
    [TestCase(typeof(TestData[]), "[{\"long\":")]
    [TestCase(typeof(int[]), "[1,")]
    [TestCase(typeof(Dictionary<string, int>), "{\"a\":")]
    [TestCase(typeof(Dictionary<string, int>), "{\"a\":1,")]
    [TestCase(typeof(Dictionary<string, int>), "{\"a\":1")]
    [TestCase(typeof(Dictionary<int, int>), "{\"1\":1,")]
    [TestCase(typeof(Dictionary<int, int>), "{\"1\":")]
    [TestCase(typeof(Dictionary<int, int>), "{")]
    [Parallelizable]
    public void Read_CutOffTypedDocument_ThrowsFormatException(Type type, string json) {
        AssertEveryReadThrows(type, json);
    }

    [TestCase("[{\"string\":\"a\"}")]
    [TestCase("[{\"string\":\"a")]
    [Parallelizable]
    public void Read_CutOffTextAsStructure_ThrowsFormatException(string json) {
        object text = json;
        object stream = ToStream(json);

        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read<TestData[]>(text));
        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read<TestData[]>(stream));
    }

    [TestCase("[1,]", "[1]")]
    [TestCase("{\"a\":1,}", "{\"a\":1}")]
    [TestCase("[{\"a\":1,},]", "[{\"a\":1}]")]
    [TestCase("", "null")]
    [TestCase("  \n", "null")]
    [TestCase("{}\0\0", "{}")]
    [TestCase("[1]\0 \n", "[1]")]
    [TestCase("1\0\0", "1")]
    [TestCase(" \t{} \r\n", "{}")]
    [TestCase("1\n", "1")]
    [TestCase("[NaN]", "[NaN]")]
    [TestCase("[01]", "[1]")]
    [TestCase("[1.]", "[1.0]")]
    [TestCase("\"\\x\"", "\"x\"")]
    [TestCase("{\"a\":1,\"a\":2}", "{\"a\":2}")]
    [Parallelizable]
    public async Task Read_KeptLeniency_ReturnsValue(string json, string canonical) {
        object expected = Pooshit.Json.Json.Read(canonical);

        object[] results = await ReadEveryWay(typeof(object), json);

        Assert.That(results, Has.All.EqualTo(expected));
    }

    [Test, Parallelizable]
    public async Task Read_BlankInputForValueType_ReturnsDefault() {
        object[] results = await ReadEveryWay(typeof(int), " ");

        Assert.That(results, Has.All.EqualTo(0));
    }

    [TestCase("{\"a\":1}{\"b\":2}", "{\"a\":1}", "{\"b\":2}")]
    [TestCase("{\"a\":1}\n{\"b\":2}", "{\"a\":1}", "{\"b\":2}")]
    [TestCase("[1][2]", "[1]", "[2]")]
    [TestCase("\"a\" \"b\"", "\"a\"", "\"b\"")]
    [TestCase("1\n2", "1", "2")]
    [TestCase("true false", "true", "false")]
    [TestCase("1,2", "1", "2")]
    [Parallelizable]
    public async Task Read_SeveralValuesRepeatedly_ReturnsEachValue(string json, string first, string second) {
        JsonReader reader = new();
        DataReader data = new(new StringReader(json));
        DataReader asyncData = new(new StringReader(json));

        object[] values = [reader.Read(typeof(object), data), reader.Read(typeof(object), data), reader.Read(typeof(object), data)];
        object[] asyncValues = [await reader.ReadAsync(typeof(object), asyncData), await reader.ReadAsync(typeof(object), asyncData), await reader.ReadAsync(typeof(object), asyncData)];

        object[] expected = [Pooshit.Json.Json.Read(first), Pooshit.Json.Json.Read(second), null];
        Assert.That(values, Is.EqualTo(expected));
        Assert.That(asyncValues, Is.EqualTo(expected));
    }

    [TestCase("{\"a\":1}\n{\"a\":2")]
    [TestCase("[1] [2")]
    [TestCase("\"a\" \"b")]
    [TestCase("1 2.")]
    [Parallelizable]
    public async Task Read_CutOffLastOfSeveralValues_ThrowsFormatException(string json) {
        JsonReader reader = new();
        DataReader data = new(new StringReader(json));
        DataReader asyncData = new(new StringReader(json));

        Assert.That(reader.Read(typeof(object), data), Is.Not.Null);
        Assert.That(await reader.ReadAsync(typeof(object), asyncData), Is.Not.Null);

        Assert.Throws<FormatException>(() => reader.Read(typeof(object), data));
        Assert.ThrowsAsync<FormatException>(() => reader.ReadAsync(typeof(object), asyncData));
    }

    [TestCase("{\"a\":1},{\"a\":2}")]
    [TestCase("1 ,2")]
    [TestCase("{\"a\":1}]")]
    [TestCase("{\"a\":1}}")]
    [Parallelizable]
    public async Task Read_NonValueAfterFirstValue_ThrowsFormatException(string json) {
        JsonReader reader = new();
        DataReader data = new(new StringReader(json));
        DataReader asyncData = new(new StringReader(json));

        Assert.That(reader.Read(typeof(object), data), Is.Not.Null);
        Assert.That(await reader.ReadAsync(typeof(object), asyncData), Is.Not.Null);

        Assert.Throws<FormatException>(() => reader.Read(typeof(object), data));
        Assert.ThrowsAsync<FormatException>(() => reader.ReadAsync(typeof(object), asyncData));
    }

    [TestCase("[1]x")]
    [TestCase("{}{}")]
    [Parallelizable]
    public void Read_TrailingContentOnSelfClosingStream_ThrowsFormatException(string json) {
        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read(new AutoclosingStream(ToStream(json))));
        Assert.ThrowsAsync<FormatException>(() => Pooshit.Json.Json.ReadAsync(new AutoclosingStream(ToStream(json))));
    }

    [Test, Parallelizable]
    public void Read_SourceFailsAfterValue_ThrowsSourceError() {
        Assert.Throws<IOException>(() => Pooshit.Json.Json.Read(new FailingStream("{\"a\":1}")));
        Assert.ThrowsAsync<IOException>(() => Pooshit.Json.Json.ReadAsync(new FailingStream("{\"a\":1}")));
    }
}
