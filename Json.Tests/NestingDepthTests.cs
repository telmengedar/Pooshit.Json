using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Json.Tests.Data;
using NUnit.Framework;
using Pooshit.Json;
using Pooshit.Json.Reader;

namespace Json.Tests;

[TestFixture, Parallelizable, Timeout(60000)]
public class NestingDepthTests {
    const int Limit = 64;
    const string LimitMessage = "Json is nested deeper than 64 levels";

    static readonly string[] Shapes = ["array", "object", "dictionary", "intdictionary", "property", "arrayproperty", "unknown"];

    static string Repeat(string part, int count) {
        return new StringBuilder(part.Length * count).Insert(0, part, count).ToString();
    }

    static string Nest(string open, string inner, string close, int count) {
        return Repeat(open, count) + inner + Repeat(close, count);
    }

    static (Type, string) Document(string shape, int depth) {
        return shape switch {
            "array" => (typeof(object), Nest("[", "", "]", depth)),
            "object" => (typeof(object), Nest("{\"a\":", "1", "}", depth)),
            "dictionary" => (typeof(Dictionary<string, object>), Nest("{\"a\":", "1", "}", depth)),
            "intdictionary" => (typeof(Dictionary<int, object>), Nest("{\"1\":", "1", "}", depth)),
            "property" => (typeof(NestedData), Nest("{\"child\":", "null", "}", depth)),
            "arrayproperty" => (typeof(NestedData), Nest("{\"children\":[", depth % 2 == 0 ? "" : "{}", "]}", depth / 2)),
            "unknown" => (typeof(NestedData), "{\"x\":" + Nest("[", "", "]", depth - 1) + ",\"child\":{}}"),
            _ => throw new ArgumentException(shape)
        };
    }

    static int Levels(object value) {
        return value switch {
            IDictionary dictionary => 1 + Deepest(dictionary.Values),
            Array array => 1 + Deepest(array),
            NestedData data => 1 + Deepest(new object[] { data.Child, data.Children }),
            _ => 0
        };
    }

    static int Deepest(IEnumerable values) {
        return values.Cast<object>().Select(Levels).DefaultIfEmpty().Max();
    }

    static MemoryStream ToStream(string json) {
        return new(Encoding.UTF8.GetBytes(json));
    }

    static List<Func<object>> SyncReads(Type type, string json) {
        List<Func<object>> reads = [
            () => Pooshit.Json.Json.Read(type, json),
            () => Pooshit.Json.Json.Read(type, ToStream(json)),
            () => new JsonReader().Read(type, new DataReader(new StringReader(json)))
        ];

        if (type != typeof(object)) {
            reads.Add(() => Pooshit.Json.Json.Read(type, (object)json));
            reads.Add(() => Pooshit.Json.Json.Read(type, (object)ToStream(json)));
        }

        return reads;
    }

    static List<Func<Task<object>>> AsyncReads(Type type, string json) {
        return [
            () => Pooshit.Json.Json.ReadAsync(type, json),
            () => Pooshit.Json.Json.ReadAsync(type, ToStream(json)),
            () => new JsonReader().ReadAsync(type, new DataReader(new StringReader(json)))
        ];
    }

    static void AssertEveryReadExceedsLimit(Type type, string json) {
        foreach (Func<object> read in SyncReads(type, json))
            Assert.That(Assert.Throws<FormatException>(() => read()).Message, Is.EqualTo(LimitMessage));
        foreach (Func<Task<object>> read in AsyncReads(type, json))
            Assert.That(Assert.ThrowsAsync<FormatException>(() => read()).Message, Is.EqualTo(LimitMessage));
    }

    static void RunOnSmallStack(Action action) {
        ExceptionDispatchInfo failure = null;
        Thread thread = new(() => {
            try {
                action();
            }
            catch (Exception e) {
                failure = ExceptionDispatchInfo.Capture(e);
            }
        }, 256 * 1024);
        thread.Start();
        thread.Join();
        failure?.Throw();
    }

    static object ReadSuspending(Type type, string json) {
        SingleThreadContext context = new();
        object result = null;
        try {
            context.Run(async () => result = await Pooshit.Json.Json.ReadAsync(type, new YieldingStream(json)));
        }
        finally {
            Assert.That(context.Continuations, Is.GreaterThan(Limit));
        }

        return result;
    }

    [Test, Parallelizable]
    public async Task Read_NestedUpToLimit_ReturnsValue([ValueSource(nameof(Shapes))] string shape) {
        (Type type, string json) = Document(shape, Limit);
        int expected = shape == "unknown" ? 2 : Limit;

        foreach (Func<object> read in SyncReads(type, json))
            Assert.That(Levels(read()), Is.EqualTo(expected));
        foreach (Func<Task<object>> read in AsyncReads(type, json))
            Assert.That(Levels(await read()), Is.EqualTo(expected));
    }

    [Test, Parallelizable]
    public void Read_NestedBeyondLimit_ThrowsFormatException([ValueSource(nameof(Shapes))] string shape, [Values(Limit + 1, 1000000)] int depth) {
        (Type type, string json) = Document(shape, depth);

        AssertEveryReadExceedsLimit(type, json);
    }

    [TestCase("[")]
    [TestCase("{\"a\":")]
    [Parallelizable]
    public void Read_UnclosedBeyondLimit_ThrowsFormatException(string open) {
        AssertEveryReadExceedsLimit(typeof(object), Repeat(open, 1000000));
    }

    [TestCase("[]")]
    [TestCase("{}")]
    [TestCase("[[{\"a\":[]}]]")]
    [Parallelizable]
    public async Task Read_ManySiblings_ReturnsEveryElement(string element) {
        string json = "[" + Repeat(element + ",", 1000) + "0]";

        foreach (Func<object> read in SyncReads(typeof(object), json))
            Assert.That(read(), Has.Length.EqualTo(1001));
        foreach (Func<Task<object>> read in AsyncReads(typeof(object), json))
            Assert.That(await read(), Has.Length.EqualTo(1001));
    }

    [Test, Parallelizable]
    public void Read_AtLimitOnSmallStack_ReturnsValue([ValueSource(nameof(Shapes))] string shape) {
        (Type type, string json) = Document(shape, Limit);
        int expected = shape == "unknown" ? 2 : Limit;

        RunOnSmallStack(() => {
            foreach (Func<object> read in SyncReads(type, json))
                Assert.That(Levels(read()), Is.EqualTo(expected));
            foreach (Func<Task<object>> read in AsyncReads(type, json))
                Assert.That(Levels(read().GetAwaiter().GetResult()), Is.EqualTo(expected));
        });
        RunOnSmallStack(() => Assert.That(Levels(ReadSuspending(type, json)), Is.EqualTo(expected)));
    }

    [Test, Parallelizable]
    public void Read_BeyondLimitOnSmallStack_ThrowsFormatException([ValueSource(nameof(Shapes))] string shape) {
        (Type type, string json) = Document(shape, Limit + 1);

        RunOnSmallStack(() => {
            foreach (Func<object> read in SyncReads(type, json))
                Assert.That(Assert.Throws<FormatException>(() => read()).Message, Is.EqualTo(LimitMessage));
            foreach (Func<Task<object>> read in AsyncReads(type, json))
                Assert.That(Assert.Throws<FormatException>(() => read().GetAwaiter().GetResult()).Message, Is.EqualTo(LimitMessage));
        });
        RunOnSmallStack(() => Assert.That(Assert.Throws<FormatException>(() => ReadSuspending(type, json)).Message, Is.EqualTo(LimitMessage)));
    }
}
