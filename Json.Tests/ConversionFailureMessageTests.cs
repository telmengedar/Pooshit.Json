using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Json.Tests.Data;
using NUnit.Framework;
using Pooshit.Json;
using Pooshit.Json.Extensions;
using Pooshit.Json.Reader;

namespace Json.Tests;

[TestFixture, Parallelizable]
public class ConversionFailureMessageTests {

    const string Marker = "hunter2secret";

    static Stream Utf8(string json) {
        return new MemoryStream(Encoding.UTF8.GetBytes(json));
    }

    static List<Func<Task>> TextRoutes(Type type, string json) {
        return [
                   () => Task.FromResult(Pooshit.Json.Json.Read(type, json)),
                   () => Pooshit.Json.Json.ReadAsync(type, json),
                   () => Task.FromResult(Pooshit.Json.Json.Read(type, Utf8(json))),
                   () => Pooshit.Json.Json.ReadAsync(type, Utf8(json)),
                   () => Task.FromResult(new JsonReader().Read(type, new DataReader(new StringReader(json)))),
                   () => new JsonReader().ReadAsync(type, new DataReader(new StringReader(json)))
               ];
    }

    static List<Func<Task>> AllRoutes(Type type, string json) {
        List<Func<Task>> routes = TextRoutes(type, json);
        routes.Add(() => Task.FromResult(Pooshit.Json.Json.Read(type, (object)Pooshit.Json.Json.Read(json))));
        return routes;
    }

    static async Task<Exception> Failure(Func<Task> read) {
        try {
            await read();
        }
        catch (Exception e) {
            return e;
        }

        Assert.Fail("read did not fail");
        return null;
    }

    static async Task<List<Exception>> Failures(List<Func<Task>> routes) {
        List<Exception> failures = [];
        foreach (Func<Task> route in routes)
            failures.Add(await Failure(route));
        return failures;
    }

    static string Rendering(Exception exception) {
        StringBuilder text = new(exception.ToString());
        foreach (DictionaryEntry entry in exception.Data)
            text.Append(entry.Key).Append(entry.Value);
        if (exception is ArgumentOutOfRangeException range)
            text.Append(range.ActualValue);
        return text.ToString();
    }

    static void AssertWithout(Exception exception, string content) {
        Assert.That(Rendering(exception), Does.Not.Contain(content));
        Assert.That(exception.InnerException, Is.Null);
    }

    [Test, Parallelizable]
    [TestCase(typeof(ValueHolder<int>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<long>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<short>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<byte>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<decimal>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<double>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<float>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<int?>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<DateTime>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<DateTime>), "\"2027-13-41\"", "13-41")]
    [TestCase(typeof(ValueHolder<TimeSpan>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<TimeSpan>), "\"99999999.00:00:00\"", "99999999")]
    [TestCase(typeof(ValueHolder<DayOfWeek>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<DayOfWeek?>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<Version>), "\"1.hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<Version>), "\"1.-777\"", "-777")]
    [TestCase(typeof(ValueHolder<int[]>), "\"1;hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<byte[]>), "\"hunter2secret\"", Marker)]
    [TestCase(typeof(ValueHolder<Dictionary<int, int>>), "{\"hunter2secret\":1}", Marker)]
    [TestCase(typeof(ValueHolder<Dictionary<DayOfWeek, int>>), "{\"hunter2secret\":1}", Marker)]
    [TestCase(typeof(ValueHolder<Dictionary<string, Dictionary<string, int>>>), "{\"a\":\"hunter2secret\"}", Marker)]
    [TestCase(typeof(ValueHolder<SortedDictionary<string, Hashtable>>), "{\"a\":\"hunter2secret\"}", Marker)]
    public async Task Read_UnconvertibleValue_KeepsValueOutOfException(Type type, string value, string content) {
        foreach (Exception failure in await Failures(AllRoutes(type, "{\"Value\":" + value + "}")))
            AssertWithout(failure, content);
    }

    [Test, Parallelizable]
    [TestCase(typeof(PathData), "{\"Xs\":[{\"Ns\":[1,\"x\"]}]}", "/Xs[0]/Ns[1]")]
    [TestCase(typeof(PathData), "{\"child\":{\"child\":{\"count\":\"x\"}}}", "/Child/Child/Count")]
    [TestCase(typeof(PathData[]), "[{},{\"Xs\":[{},{\"Count\":\"x\"}]}]", "[1]/Xs[1]/Count")]
    [TestCase(typeof(int[]), "[1,\"x\"]", "[1]")]
    public async Task Read_UnconvertibleValue_NamesTypeAndPath(Type type, string json, string path) {
        foreach (Exception failure in await Failures(AllRoutes(type, json)))
            Assert.That(failure.Message, Is.EqualTo($"Unable to convert String to System.Int32 at '{path}'"));
    }

    [Test, Parallelizable]
    public async Task Read_UnconvertibleRootValue_NamesRootPath() {
        foreach (Exception failure in await Failures(TextRoutes(typeof(int), "\"x\"")))
            Assert.That(failure.Message, Is.EqualTo("Unable to convert String to System.Int32 at '/'"));
    }

    [Test, Parallelizable]
    [TestCase(typeof(PathData), "{\"Child\":{\"Ns\":[1],\"Child\":{}},\"Ns\":[2],\"Count\":\"x\"}", "/Count")]
    [TestCase(typeof(int[][]), "[[1],[\"x\"]]", "[1][0]")]
    public async Task Read_FailureAfterNestedSibling_NamesOwnPath(Type type, string json, string path) {
        foreach (Exception failure in await Failures(AllRoutes(type, json)))
            Assert.That(failure.Message, Is.EqualTo($"Unable to convert String to System.Int32 at '{path}'"));
    }

    [Test, Parallelizable]
    [TestCase(typeof(ValueHolder<int>), "{\"Value\":\"x\"}", typeof(FormatException))]
    [TestCase(typeof(ValueHolder<int>), "{\"Value\":\"99999999999\"}", typeof(OverflowException))]
    [TestCase(typeof(ValueHolder<int>), "{\"Value\":99999999999}", typeof(OverflowException))]
    [TestCase(typeof(ValueHolder<int>), "{\"Value\":99999999999999999999}", typeof(OverflowException))]
    [TestCase(typeof(ValueHolder<Uri>), "{\"Value\":\"x\"}", typeof(InvalidCastException))]
    [TestCase(typeof(ValueHolder<DayOfWeek>), "{\"Value\":\"x\"}", typeof(ArgumentException))]
    [TestCase(typeof(ValueHolder<Version>), "{\"Value\":\"1.-777\"}", typeof(ArgumentOutOfRangeException))]
    public async Task Read_UnconvertibleValue_KeepsExceptionType(Type type, string json, Type expected) {
        foreach (Exception failure in await Failures(TextRoutes(type, json))) {
            Assert.That(failure, Is.TypeOf(expected));
            Assert.That(failure.InnerException, Is.Null);
            Assert.That(failure.Message, Does.StartWith("Unable to convert "));
        }
    }

    [Test, Parallelizable]
    [TestCase(typeof(ValueHolder<Dictionary<int, int>>), "{\"Value\":{\"hunter2secret\":1}}", "/Value/{key}")]
    [TestCase(typeof(ValueHolder<Dictionary<string, int>>), "{\"Value\":{\"hunter2secret\":\"x\"}}", "/Value/*")]
    public async Task Read_FailureInDictionary_KeepsKeyOutOfException(Type type, string json, string path) {
        foreach (Exception failure in await Failures(AllRoutes(type, json))) {
            AssertWithout(failure, Marker);
            Assert.That(failure.Message, Does.EndWith($" at '{path}'"));
        }
    }

    [Test, Parallelizable]
    [TestCase(typeof(object), "{\"hunter2secret\":[nope]}", "/*[0]")]
    [TestCase(typeof(PathData), "{\"hunter2secret\":nope}", "/*")]
    [TestCase(typeof(PathData), "{\"Count\":1,hunter2secret:2}", "/")]
    public async Task Read_FailureAtUnnamedPlace_KeepsKeyOutOfException(Type type, string json, string path) {
        foreach (Exception failure in await Failures(TextRoutes(type, json))) {
            AssertWithout(failure, Marker);
            Assert.That(failure.Message, Does.EndWith($" '{path}'"));
        }
    }

    [Test, Parallelizable]
    [TestCase(typeof(object), "hunter2secret", Marker, "System.Object at '/'")]
    [TestCase(typeof(int), "2027-01-02", "2027", "System.Int32 at '/'")]
    [TestCase(typeof(PathData), "{\"Count\":+49-170}", "49-170", "System.Int32 at '/Count'")]
    [TestCase(typeof(PathData), "{\"Ns\":[1,hunter2secret]}", Marker, "System.Int32 at '/Ns[1]'")]
    [TestCase(typeof(PathData), "{\"other\":hunter2secret}", Marker, "System.Object at '/*'")]
    public async Task Read_UnreadableToken_KeepsTokenOutOfException(Type type, string json, string content, string place) {
        foreach (Exception failure in await Failures(TextRoutes(type, json))) {
            AssertWithout(failure, content);
            Assert.That(failure, Is.TypeOf<FormatException>());
            Assert.That(failure.Message, Is.EqualTo("Unable to convert a bare token to " + place));
        }
    }

    [Test, Parallelizable]
    public async Task Read_BadUnicodeEscape_KeepsDigitsOutOfException() {
        foreach (Exception failure in await Failures(TextRoutes(typeof(PathData), "{\"Child\":\"\\uzq9x\"}"))) {
            AssertWithout(failure, "zq9x");
            Assert.That(failure.Message, Is.EqualTo("Invalid unicode escape in json at or after '/Child'"));
        }
    }

    [Test, Parallelizable]
    [TestCase("{\"Count\":\"1\"hunter}", "Unexpected character in json at or after '/Count'")]
    [TestCase("{\"Count\" 7}", "Unexpected character in json at or after '/'")]
    [TestCase("{\"Ns\":[1}", "Unexpected character '}' in json at or after '/Ns[0]'")]
    public async Task Read_UnexpectedCharacter_NamesOnlyPunctuation(string json, string message) {
        foreach (Exception failure in await Failures(TextRoutes(typeof(PathData), json)))
            Assert.That(failure.Message, Is.EqualTo(message));
    }

    [Test, Parallelizable]
    [TestCase("{\"Count\":[1]}", "System.Int32 at '/Count'")]
    [TestCase("{\"Count\":1,[1]:2}", "System.String at '/'")]
    public async Task Read_ArrayForNonArrayType_NamesTypeAndPath(string json, string place) {
        foreach (Exception failure in await Failures(TextRoutes(typeof(PathData), json)))
            Assert.That(failure.Message, Is.EqualTo("Unable to convert an array to " + place));
    }

    [Test, Parallelizable]
    public void Read_NullForValueTypeInStructure_ThrowsInvalidOperation() {
        Dictionary<string, object> structure = new() { ["Count"] = null };

        InvalidOperationException failure = Assert.Throws<InvalidOperationException>(() => Pooshit.Json.Json.Read<PathData>((object)structure));

        Assert.That(failure.InnerException, Is.Null);
        Assert.That(failure.Message, Is.EqualTo("Unable to convert null to System.Int32 at '/Count'"));
    }

    [Test, Parallelizable]
    public async Task Read_ScalarForNestedDictionary_ThrowsInvalidCast() {
        Type type = typeof(Dictionary<string, Dictionary<string, int>>);

        foreach (Exception failure in await Failures(AllRoutes(type, "{\"a\":\"x\"}")))
            Assert.That(failure, Is.TypeOf<InvalidCastException>());
    }

    [Test, Parallelizable]
    public async Task Read_UnsupportedTypeName_KeepsHintAndDropsName() {
        foreach (Exception failure in await Failures(AllRoutes(typeof(ValueHolder<Type>), "{\"Value\":\"hunter2secret[]\"}"))) {
            AssertWithout(failure, Marker);
            Assert.That(failure.Message, Does.StartWith("Unable to convert String to System.Type at '/Value': "));
            Assert.That(failure.Message, Does.Contain("Json.SetCustomConverter"));
        }
    }

    [Test, Parallelizable]
    public async Task Read_CustomConverterThrows_KeepsValueOutOfException() {
        Pooshit.Json.Json.SetCustomConverter(typeof(string), typeof(ConvertedValue), value => throw new FormatException((string)value));
        Pooshit.Json.Json.SetCustomConverter(typeof(long), typeof(ConvertedValue), value => throw new TimeoutException(value.ToString()));
        const string ConverterPlace = "to Json.Tests.Data.ConvertedValue at '/Value'";

        foreach (Exception failure in await Failures(AllRoutes(typeof(ValueHolder<ConvertedValue>), "{\"Value\":\"hunter2secret\"}"))) {
            AssertWithout(failure, Marker);
            Assert.That(failure.Message, Is.EqualTo("Unable to convert String " + ConverterPlace));
        }

        foreach (Exception failure in await Failures(AllRoutes(typeof(ValueHolder<ConvertedValue>), "{\"Value\":918273}"))) {
            AssertWithout(failure, "918273");
            Assert.That(failure, Is.TypeOf<FormatException>());
            Assert.That(failure.Message, Is.EqualTo("Unable to convert Int64 " + ConverterPlace + " (TimeoutException)"));
        }
    }

    [Test, Parallelizable]
    public void Read_ErrorHandler_ReceivesMessageWithoutValue() {
        Dictionary<string, object> structure = new() { ["Count"] = Marker };
        List<Exception> received = [];

        Pooshit.Json.Json.Read<PathData>(structure, (exception, _, _) => {
            received.Add(exception);
            return 0;
        });

        Assert.That(received, Has.Count.EqualTo(1));
        AssertWithout(received.Single(), Marker);
        Assert.That(received.Single().Message, Is.EqualTo("Unable to convert String to System.Int32 at '/Count'"));
    }

    [Test, Parallelizable]
    public async Task Read_ReusedReaderAfterFailure_StartsPathAtRoot() {
        JsonReader reader = new();
        const string NestedDocument = "{\"Child\":{\"Child\":{\"Count\":\"x\"}}}";

        await Failure(() => Task.FromResult(reader.Read(typeof(PathData), new DataReader(new StringReader(NestedDocument)))));
        Exception afterSync = await Failure(() => Task.FromResult(reader.Read(typeof(int), new DataReader(new StringReader("\"x\"")))));
        await Failure(() => reader.ReadAsync(typeof(PathData), new DataReader(new StringReader(NestedDocument))));
        Exception afterAsync = await Failure(() => reader.ReadAsync(typeof(int), new DataReader(new StringReader("\"x\""))));

        Assert.That(afterSync.Message, Does.EndWith(" at '/'"));
        Assert.That(afterAsync.Message, Does.EndWith(" at '/'"));
    }

    static void RegisterEchoConverter() {
        Pooshit.Json.Json.SetCustomConverter(typeof(string), typeof(MisconvertedValue), value => value);
    }

    [Test, Parallelizable]
    [TestCase(typeof(Dictionary<string, MisconvertedValue>), "{\"a\":\"hunter2secret\"}", "MisconvertedValue at '/*'")]
    [TestCase(typeof(Dictionary<MisconvertedValue, int>), "{\"hunter2secret\":1}", "MisconvertedValue at '/{key}'")]
    public async Task Read_ConverterReturnsOtherTypeForEntry_KeepsInputOutOfException(Type type, string json, string place) {
        RegisterEchoConverter();

        foreach (Exception failure in await Failures(AllRoutes(type, json))) {
            AssertWithout(failure, Marker);
            Assert.That(failure, Is.TypeOf<ArgumentException>());
            Assert.That(failure.Message, Is.EqualTo("Unable to convert String to Json.Tests.Data." + place));
        }
    }

    [Test, Parallelizable]
    public void Read_ErrorHandlerReturnsValueForEntry_KeepsValueOutOfException() {
        object structure = new Dictionary<string, object> { ["a"] = Marker };

        ArgumentException failure = Assert.Throws<ArgumentException>(() => Pooshit.Json.Json.Read<Dictionary<string, int>>(structure, (_, _, value) => value));

        AssertWithout(failure, Marker);
        Assert.That(failure.Message, Is.EqualTo("Unable to convert String to System.Int32 at '/*'"));
    }

    [Test, Parallelizable]
    public void Read_ErrorHandlerReturnsValueForMemberOrElement_KeepsValueOutOfException() {
        object member = new Dictionary<string, object> { ["Count"] = Marker };
        object element = new object[] { Marker };

        ArgumentException memberFailure = Assert.Throws<ArgumentException>(() => Pooshit.Json.Json.Read<PathData>(member, (_, _, value) => value));
        InvalidCastException elementFailure = Assert.Throws<InvalidCastException>(() => Pooshit.Json.Json.Read<int[]>(element, (_, _, value) => value));

        AssertWithout(memberFailure, Marker);
        AssertWithout(elementFailure, Marker);
        Assert.That(memberFailure.Message, Is.EqualTo("Unable to convert String to System.Int32 at '/Count'"));
        Assert.That(elementFailure.Message, Is.EqualTo("Unable to convert String to System.Int32 at '[0]'"));
    }

    [Test, Parallelizable]
    [TestCase(typeof(ValueHolder<MisconvertedValue>), "{\"Value\":\"hunter2secret\"}", typeof(ArgumentException), "'/Value'")]
    [TestCase(typeof(MisconvertedValue[]), "[\"hunter2secret\"]", typeof(InvalidCastException), "'[0]'")]
    public async Task Read_ConverterReturnsOtherTypeOutsideDictionary_KeepsValueOutOfException(Type type, string json, Type expected, string path) {
        RegisterEchoConverter();

        foreach (Exception failure in await Failures(AllRoutes(type, json))) {
            AssertWithout(failure, Marker);
            Assert.That(failure, Is.TypeOf(expected));
            Assert.That(failure.Message, Is.EqualTo("Unable to convert String to Json.Tests.Data.MisconvertedValue at " + path));
        }
    }

    [Test, Parallelizable]
    public async Task Read_DigitStringForNullableEnum_ThrowsNotSupported() {
        foreach (Exception failure in await Failures(AllRoutes(typeof(ValueHolder<DayOfWeek?>), "{\"Value\":\"5\"}"))) {
            Assert.That(failure, Is.TypeOf<NotSupportedException>());
            Assert.That(failure.Message, Does.EndWith(" at '/Value'"));
        }
    }

    [Test, Parallelizable]
    [TestCase("{\"Counts\":{\"a\":1},\"Count\":\"x\"}")]
    [TestCase("{\"Bag\":{\"a\":1},\"Count\":\"x\"}")]
    [TestCase("{\"Child\":{},\"Count\":\"x\"}")]
    public async Task Read_FailureAfterDictionarySibling_NamesOwnPath(string json) {
        foreach (Exception failure in await Failures(AllRoutes(typeof(DictionaryPathData), json)))
            Assert.That(failure.Message, Is.EqualTo("Unable to convert String to System.Int32 at '/Count'"));
    }

    [Test, Parallelizable]
    [TestCase(typeof(Dictionary<string, int>))]
    [TestCase(typeof(object))]
    public async Task Read_ArrayAsLaterDictionaryKey_NamesDictionaryPath(Type type) {
        foreach (Exception failure in await Failures(TextRoutes(type, "{\"a\":1,[1]:2}")))
            Assert.That(failure.Message, Is.EqualTo("Unable to convert an array to System.String at '/'"));
    }

    [Test, Parallelizable]
    public async Task Read_FailingElementBeforeOthers_NamesItsIndex() {
        foreach (Exception failure in await Failures(AllRoutes(typeof(int[]), "[\"x\",1,2]")))
            Assert.That(failure.Message, Is.EqualTo("Unable to convert String to System.Int32 at '[0]'"));
    }

    [Test, Parallelizable]
    [TestCase(typeof(Uri), 5L, "Int64 to System.Uri")]
    [TestCase(typeof(Hashtable), null, "Dictionary`2 to System.Collections.Hashtable")]
    public void Read_UnsupportedStructureTarget_NamesTypes(Type type, object scalar, string types) {
        object structure = scalar ?? new Dictionary<string, object>();

        InvalidCastException failure = Assert.Throws<InvalidCastException>(() => Pooshit.Json.Json.Read(type, structure));

        Assert.That(failure.Message, Is.EqualTo($"Unable to convert {types} at '/'"));
    }

    [Test, Parallelizable]
    [TestCase("{\"Count\":\"1\"{", '{')]
    [TestCase("{\"Count\":\"1\"[", '[')]
    [TestCase("{\"Count\":\"1\"]", ']')]
    [TestCase("{\"Count\":\"1\":", ':')]
    [TestCase("{\"Count\",1}", ',')]
    [TestCase("{\"Count\" \"1\"}", '"')]
    public async Task Read_UnexpectedPunctuation_NamesCharacter(string json, char character) {
        foreach (Exception failure in await Failures(TextRoutes(typeof(PathData), json)))
            Assert.That(failure.Message, Does.StartWith($"Unexpected character '{character}' in json"));
    }

    [Test, Parallelizable]
    public async Task Read_ConverterRunsOutOfMemory_PassesExceptionThrough() {
        Pooshit.Json.Json.SetCustomConverter(typeof(bool), typeof(ConvertedValue), _ => throw new OutOfMemoryException("passed"));

        foreach (Exception failure in await Failures(AllRoutes(typeof(ValueHolder<ConvertedValue>), "{\"Value\":true}"))) {
            Assert.That(failure, Is.TypeOf<OutOfMemoryException>());
            Assert.That(failure.Message, Is.EqualTo("passed"));
        }
    }

    [Test, Parallelizable]
    [TestCase(typeof(PathData), "{\"Count\":[918273]}", typeof(ArgumentException), "System.Int32 at '/Count'")]
    [TestCase(typeof(int[]), "[[918273]]", typeof(InvalidCastException), "System.Int32 at '[0]'")]
    [TestCase(typeof(Dictionary<string, int>), "{\"hunter2secret\":[918273]}", typeof(ArgumentException), "System.Int32 at '/*'")]
    [TestCase(typeof(int), "[918273]", typeof(ArgumentException), "System.Int32 at '/'")]
    public void Read_ArrayForScalarInStructure_NamesTypeAndPath(Type type, string json, Type expected, string place) {
        object structure = Pooshit.Json.Json.Read(json);

        Exception failure = Assert.Catch(() => Pooshit.Json.Json.Read(type, structure));

        AssertWithout(failure, "918273");
        AssertWithout(failure, Marker);
        Assert.That(failure, Is.TypeOf(expected));
        Assert.That(failure.Message, Is.EqualTo("Unable to convert an array to " + place));
    }

    [Test, Parallelizable]
    [TestCase(typeof(PathData), "{\"Ns\":{}}", "System.Int32[] at '/Ns'")]
    [TestCase(typeof(int[]), "{}", "System.Int32[] at '/'")]
    [TestCase(typeof(IDictionary<int, int>), "{}", "System.Collections.Generic.IDictionary`2[System.Int32,System.Int32] at '/'")]
    public async Task Read_ObjectForUncreatableType_NamesTypeAndPath(Type type, string json, string place) {
        foreach (Exception failure in await Failures(TextRoutes(type, json))) {
            Assert.That(failure, Is.TypeOf<MissingMethodException>());
            Assert.That(failure.InnerException, Is.Null);
            Assert.That(failure.Message, Is.EqualTo("Unable to convert an object to " + place));
        }
    }

    [Test, Parallelizable]
    public async Task Read_EmptyTextForEnumInGenericOverload_NamesTypeAndPath() {
        const string EmptyText = "\"\"";
        List<Func<Task>> overloads = [
                                         () => Task.FromResult(Pooshit.Json.Json.Read<DayOfWeek>(EmptyText)),
                                         () => Pooshit.Json.Json.ReadAsync<DayOfWeek>(EmptyText),
                                         () => Task.FromResult(Pooshit.Json.Json.Read<DayOfWeek>((object)EmptyText)),
                                         () => Task.FromResult(Pooshit.Json.Json.Read<DayOfWeek>(Utf8(EmptyText))),
                                         () => Task.FromResult(Pooshit.Json.Json.Read<DayOfWeek>(Utf8(EmptyText), JsonOptions.Default)),
                                         () => Pooshit.Json.Json.ReadAsync<DayOfWeek>(Utf8(EmptyText)),
                                         () => Pooshit.Json.Json.ReadAsync<DayOfWeek>(Utf8(EmptyText), JsonOptions.Default)
                                     ];

        foreach (Exception failure in await Failures(overloads)) {
            Assert.That(failure, Is.TypeOf<FormatException>());
            Assert.That(failure.InnerException, Is.Null);
            Assert.That(failure.Message, Is.EqualTo("Unable to convert null to System.DayOfWeek at '/' (NullReferenceException)"));
        }
    }

    [Test, Parallelizable]
    public void Select_EmptyTextForEnum_NamesCallerPath() {
        Dictionary<string, object> data = new() { ["a"] = "" };

        FormatException failure = Assert.Throws<FormatException>(() => JPath.Select<DayOfWeek>(data, "a"));

        Assert.That(failure.InnerException, Is.Null);
        Assert.That(failure.Message, Is.EqualTo("Unable to convert null to System.DayOfWeek at 'a' (NullReferenceException)"));
    }

    [Test, Parallelizable]
    public void Read_HandlerReturnsSmallerType_ReadsValue() {
        Dictionary<string, object> member = new() { ["Value"] = "x" };
        Dictionary<string, object> number = new() { ["Count"] = "x" };
        object elements = new object[] { "x" };

        ValueHolder<long> widened = Pooshit.Json.Json.Read<ValueHolder<long>>((object)member, (_, _, _) => 5);
        long[] widenedElements = Pooshit.Json.Json.Read<long[]>(elements, (_, _, _) => 5);
        PathData defaulted = Pooshit.Json.Json.Read<PathData>((object)number, (_, _, _) => null);

        Assert.That(widened.Value, Is.EqualTo(5L));
        Assert.That(widenedElements, Is.EqualTo(new[] { 5L }));
        Assert.That(defaulted.Count, Is.EqualTo(0));
    }

    [Test, Parallelizable]
    public async Task Read_SetterThrows_PassesExceptionThrough() {
        foreach (Exception failure in await Failures(AllRoutes(typeof(ThrowingSetterData), "{\"Value\":1}"))) {
            Assert.That(failure, Is.TypeOf<TargetInvocationException>());
            Assert.That(failure.InnerException.Message, Is.EqualTo("rejected by setter"));
        }

        foreach (Exception failure in await Failures(AllRoutes(typeof(GeneratedThrowingSetterData), "{\"Value\":1}"))) {
            Assert.That(failure, Is.TypeOf<ArgumentException>());
            Assert.That(failure.Message, Is.EqualTo("rejected by setter"));
        }
    }

    [Test, Parallelizable]
    public void Read_SetterThrowsOnWidenedValue_PassesExceptionThrough() {
        object structure = new Dictionary<string, object> { ["Value"] = "x" };

        TargetInvocationException failure = Assert.Throws<TargetInvocationException>(() => Pooshit.Json.Json.Read<ThrowingSetterData>(structure, (_, _, _) => (short)5));

        Assert.That(failure.InnerException.Message, Is.EqualTo("rejected by setter"));
    }

    [Test, Parallelizable]
    public async Task Read_ConstructorThrows_PassesExceptionThrough() {
        foreach (Exception failure in await Failures(AllRoutes(typeof(ThrowingConstructorData), "{}"))) {
            Assert.That(failure, Is.TypeOf<TargetInvocationException>());
            Assert.That(failure.InnerException.Message, Is.EqualTo("rejected by constructor"));
        }
    }

    [Test, Parallelizable]
    public async Task Read_OwnDictionaryRejectsFittingEntry_PassesExceptionThrough() {
        foreach (Exception failure in await Failures(AllRoutes(typeof(RejectingDictionary<string, int>), "{\"a\":1}"))) {
            Assert.That(failure, Is.TypeOf<ArgumentException>());
            Assert.That(failure.Message, Is.EqualTo("rejected by dictionary"));
        }
    }

    [Test, Parallelizable]
    public async Task Read_DigitKeyForEnumDictionary_ReadsEntry() {
        foreach (Func<Task> route in AllRoutes(typeof(Dictionary<DayOfWeek, int>), "{\"5\":1}")) {
            Task<object> read = (Task<object>)route();

            Assert.That(await read, Is.EqualTo(new Dictionary<DayOfWeek, int> { [DayOfWeek.Friday] = 1 }));
        }
    }

    [Test, Parallelizable]
    public async Task Read_EmptyTextAsTypeKey_NamesKeyPath() {
        foreach (Exception failure in await Failures(AllRoutes(typeof(Dictionary<Type, int>), "{\"\":1}"))) {
            Assert.That(failure, Is.TypeOf<ArgumentException>());
            Assert.That(failure.InnerException, Is.Null);
            Assert.That(failure.Message, Is.EqualTo("Unable to convert null to System.Type at '/{key}'"));
        }
    }

    [Test, Parallelizable]
    public async Task Read_ConverterThrowsNotSupported_KeepsTypeWithoutValue() {
        Pooshit.Json.Json.SetCustomConverter(typeof(double), typeof(ConvertedValue), _ => throw new NotSupportedException(Marker));

        foreach (Exception failure in await Failures(AllRoutes(typeof(ValueHolder<ConvertedValue>), "{\"Value\":1.5}"))) {
            AssertWithout(failure, Marker);
            Assert.That(failure, Is.TypeOf<NotSupportedException>());
            Assert.That(failure.Message, Is.EqualTo("Unable to convert Double to Json.Tests.Data.ConvertedValue at '/Value'"));
        }
    }

    [Test, Parallelizable]
    public void Select_UnconvertibleValue_NamesCallerPath() {
        Dictionary<string, object> data = new() { ["a"] = new Dictionary<string, object> { ["b"] = Marker } };

        FormatException failure = Assert.Throws<FormatException>(() => JPath.Select<int>(data, "a/b"));

        AssertWithout(failure, Marker);
        Assert.That(failure.Message, Is.EqualTo("Unable to convert String to System.Int32 at 'a/b'"));
    }

    [Test, Parallelizable]
    public void ReadType_UnconvertibleValue_NamesPropertyPath() {
        Dictionary<string, object> data = new() { ["count"] = Marker };

        FormatException failure = Assert.Throws<FormatException>(() => data.ReadType(typeof(PathData)));

        AssertWithout(failure, Marker);
        Assert.That(failure.Message, Is.EqualTo("Unable to convert String to System.Int32 at '/Count'"));
    }

    [Test, Parallelizable]
    public void ReadArray_UnconvertibleElement_NamesIndexPath() {
        object[] data = [1, Marker];

        FormatException failure = Assert.Throws<FormatException>(() => data.ReadArray<int>());

        AssertWithout(failure, Marker);
        Assert.That(failure.Message, Is.EqualTo("Unable to convert String to System.Int32 at '[1]'"));
    }

    [Test, Parallelizable]
    public void ReadValueAsArray_UnconvertibleScalar_NamesRootPath() {
        FormatException failure = Assert.Throws<FormatException>(() => ((object)Marker).ReadValueAsArray(typeof(int)));

        AssertWithout(failure, Marker);
        Assert.That(failure.Message, Is.EqualTo("Unable to convert String to System.Int32 at '/'"));
    }

    [Test, Parallelizable]
    public void ReadStructureValue_UnconvertibleScalar_NamesRootPath() {
        FormatException failure = Assert.Throws<FormatException>(() => ((object)Marker).ReadStructureValue(typeof(int)));

        AssertWithout(failure, Marker);
        Assert.That(failure.Message, Is.EqualTo("Unable to convert String to System.Int32 at '/'"));
    }
}
