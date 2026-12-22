using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Json.Tests.Data;
using NUnit.Framework;
using Pooshit.Json;

namespace Json.Tests;

[TestFixture, Parallelizable]
public class StringNumberConversionTests {
    static readonly Type[] NumberTypes = [typeof(decimal), typeof(decimal?), typeof(double), typeof(double?), typeof(float), typeof(float?)];
    static readonly string[] CommaValues = ["7,50", "1,000", "1,000.50"];

    static string MemberName(Type type) {
        Type underlying = Nullable.GetUnderlyingType(type);
        return underlying == null ? type.Name : "Nullable" + underlying.Name;
    }

    static Stream StreamOf(string json) => new MemoryStream(Encoding.UTF8.GetBytes(json));

    static object MemberValue(object data, Type type) => data.GetType().GetProperty(MemberName(type)).GetValue(data);

    static double Number(object value) => System.Convert.ToDouble(value, CultureInfo.InvariantCulture);

    [Test, Parallelizable]
    public void Read_StringWithComma_Throws([ValueSource(nameof(NumberTypes))] Type type, [ValueSource(nameof(CommaValues))] string value) {
        string json = $"\"{value}\"";

        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read(type, json));
        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read(type, StreamOf(json)));
    }

    [Test, Parallelizable]
    public void ReadAsync_StringWithComma_Throws([ValueSource(nameof(NumberTypes))] Type type, [ValueSource(nameof(CommaValues))] string value) {
        string json = $"\"{value}\"";

        Assert.ThrowsAsync<FormatException>(() => Pooshit.Json.Json.ReadAsync(type, json));
        Assert.ThrowsAsync<FormatException>(() => Pooshit.Json.Json.ReadAsync(type, StreamOf(json)));
    }

    [Test, Parallelizable]
    public void Read_MemberStringWithComma_Throws([ValueSource(nameof(NumberTypes))] Type type, [ValueSource(nameof(CommaValues))] string value) {
        string json = $"{{\"{MemberName(type)}\":\"{value}\"}}";

        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read<NumberData>(json));
        Assert.ThrowsAsync<FormatException>(() => Pooshit.Json.Json.ReadAsync<NumberData>(json));
    }

    [Test, Parallelizable]
    public void Read_ElementStringWithComma_Throws([ValueSource(nameof(NumberTypes))] Type type, [ValueSource(nameof(CommaValues))] string value) {
        string json = $"[\"1.5\",\"{value}\"]";

        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read(type.MakeArrayType(), json));
        Assert.ThrowsAsync<FormatException>(() => Pooshit.Json.Json.ReadAsync(type.MakeArrayType(), json));
    }

    [Test, Parallelizable]
    public void Read_DictionaryValueStringWithComma_Throws([ValueSource(nameof(NumberTypes))] Type type, [ValueSource(nameof(CommaValues))] string value) {
        Type dictionaryType = typeof(Dictionary<,>).MakeGenericType(typeof(string), type);
        string json = $"{{\"key\":\"{value}\"}}";

        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read(dictionaryType, json));
        Assert.ThrowsAsync<FormatException>(() => Pooshit.Json.Json.ReadAsync(dictionaryType, json));
    }

    [Test, Parallelizable]
    public void Read_DictionaryKeyStringWithComma_Throws([ValueSource(nameof(NumberTypes))] Type type, [ValueSource(nameof(CommaValues))] string value) {
        Type dictionaryType = typeof(Dictionary<,>).MakeGenericType(type, typeof(string));
        string json = $"{{\"{value}\":\"x\"}}";

        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read(dictionaryType, json));
        Assert.ThrowsAsync<FormatException>(() => Pooshit.Json.Json.ReadAsync(dictionaryType, json));
    }

    [Test, Parallelizable]
    public void Read_StructureMemberStringWithComma_Throws([ValueSource(nameof(NumberTypes))] Type type, [ValueSource(nameof(CommaValues))] string value) {
        Dictionary<string, object> structure = new() { [MemberName(type)] = value };

        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read<NumberData>((object)structure));
    }

    [Test, Parallelizable]
    public void Read_StructureElementStringWithComma_Throws([ValueSource(nameof(NumberTypes))] Type type, [ValueSource(nameof(CommaValues))] string value) {
        object[] structure = [value];

        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read(type.MakeArrayType(), (object)structure));
    }

    [Test, Parallelizable]
    public void Read_StructureSingleStringWithCommaForArrayMember_Throws([ValueSource(nameof(CommaValues))] string value) {
        Dictionary<string, object> structure = new() { ["decimals"] = value };

        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read<NumberData>((object)structure));
    }

    [Test, Parallelizable]
    public void Read_StructureStringWithCommaAndErrorHandler_PassesFailureToHandler() {
        Dictionary<string, object> structure = new() { ["decimal"] = "7,50" };
        List<object> failed = [];

        Pooshit.Json.Json.Read<NumberData>((object)structure, (e, type, value) => {
            failed.Add(value);
            return -1m;
        });

        Assert.That(failed, Is.EqualTo(new object[] { "7,50" }));
    }

    [Test, Parallelizable]
    public void Select_StringWithComma_Throws([ValueSource(nameof(CommaValues))] string value) {
        object structure = Pooshit.Json.Json.Read<object>($"{{\"v\":\"{value}\"}}");

        Assert.Throws<FormatException>(() => JPath.Select<decimal>(structure, "v"));
        Assert.Throws<FormatException>(() => JPath.Select<decimal?>(structure, "v"));
        Assert.Throws<FormatException>(() => JPath.Select<double>(structure, "v"));
        Assert.Throws<FormatException>(() => JPath.Select<double?>(structure, "v"));
        Assert.Throws<FormatException>(() => JPath.Select<float>(structure, "v"));
        Assert.Throws<FormatException>(() => JPath.Select<float?>(structure, "v"));
    }

    [Test, Parallelizable]
    public async Task Read_StringWithDecimalPoint_ReturnsNumberOnEveryRoute([ValueSource(nameof(NumberTypes))] Type type) {
        string member = MemberName(type);
        string memberJson = $"{{\"{member}\":\"7.50\"}}";
        Type arrayType = type.MakeArrayType();
        Type dictionaryType = typeof(Dictionary<,>).MakeGenericType(typeof(string), type);
        Type keyedType = typeof(Dictionary<,>).MakeGenericType(type, typeof(string));
        Dictionary<string, object> structure = new() { [member] = "7.50" };

        Assert.That(Number(Pooshit.Json.Json.Read(type, "\"7.50\"")), Is.EqualTo(7.5));
        Assert.That(Number(await Pooshit.Json.Json.ReadAsync(type, "\"7.50\"")), Is.EqualTo(7.5));
        Assert.That(Number(Pooshit.Json.Json.Read(type, StreamOf("\"7.50\""))), Is.EqualTo(7.5));
        Assert.That(Number(await Pooshit.Json.Json.ReadAsync(type, StreamOf("\"7.50\""))), Is.EqualTo(7.5));
        Assert.That(Number(MemberValue(Pooshit.Json.Json.Read<NumberData>(memberJson), type)), Is.EqualTo(7.5));
        Assert.That(Number(MemberValue(await Pooshit.Json.Json.ReadAsync<NumberData>(memberJson), type)), Is.EqualTo(7.5));
        Assert.That(Number(((Array)Pooshit.Json.Json.Read(arrayType, "[\"7.50\"]")).GetValue(0)), Is.EqualTo(7.5));
        Assert.That(Number(((Array)await Pooshit.Json.Json.ReadAsync(arrayType, "[\"7.50\"]")).GetValue(0)), Is.EqualTo(7.5));
        Assert.That(Number(((IDictionary)Pooshit.Json.Json.Read(dictionaryType, "{\"key\":\"7.50\"}"))["key"]), Is.EqualTo(7.5));
        Assert.That(Number(((IDictionary)await Pooshit.Json.Json.ReadAsync(dictionaryType, "{\"key\":\"7.50\"}"))["key"]), Is.EqualTo(7.5));
        Assert.That(((IDictionary)Pooshit.Json.Json.Read(keyedType, "{\"7.50\":\"x\"}")).Count, Is.EqualTo(1));
        Assert.That(((IDictionary)await Pooshit.Json.Json.ReadAsync(keyedType, "{\"7.50\":\"x\"}")).Count, Is.EqualTo(1));
        Assert.That(Number(MemberValue(Pooshit.Json.Json.Read<NumberData>((object)structure), type)), Is.EqualTo(7.5));
        Assert.That(Number(((Array)Pooshit.Json.Json.Read(arrayType, (object)new object[] { "7.50" })).GetValue(0)), Is.EqualTo(7.5));
    }

    [Test, Parallelizable]
    public void Read_StructureSingleStringWithDecimalPointForArrayMember_ReturnsArray() {
        Dictionary<string, object> structure = new() { ["decimals"] = "7.50" };

        NumberData result = Pooshit.Json.Json.Read<NumberData>((object)structure);

        Assert.That(result.Decimals, Is.EqualTo(new[] { 7.5m }));
    }

    [Test, Parallelizable]
    public void Read_StringUnderCommaDecimalCulture_ParsesInvariant([ValueSource(nameof(NumberTypes))] Type type) {
        CultureInfo commaCulture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        commaCulture.NumberFormat.NumberDecimalSeparator = ",";
        commaCulture.NumberFormat.NumberGroupSeparator = ".";
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = commaCulture;

        try {
            Assert.That(double.Parse("7,50", CultureInfo.CurrentCulture), Is.EqualTo(7.5));
            Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read(type, "\"7,50\""));
            Assert.That(Number(Pooshit.Json.Json.Read(type, "\"7.50\"")), Is.EqualTo(7.5));
        }
        finally {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [TestCase("7.50", 7.5)]
    [TestCase("1000.50", 1000.5)]
    [TestCase(" 7.5 ", 7.5)]
    [TestCase("+7.5", 7.5)]
    [TestCase("-7.5", -7.5)]
    [TestCase(".5", 0.5)]
    [TestCase("5.", 5.0)]
    [Parallelizable]
    public void Select_InvariantString_ReturnsNumber(string value, double expected) {
        Dictionary<string, object> structure = new() { ["v"] = value };

        Assert.That(JPath.Select<decimal>(structure, "v"), Is.EqualTo((decimal)expected));
        Assert.That(JPath.Select<double>(structure, "v"), Is.EqualTo(expected));
        Assert.That(JPath.Select<float>(structure, "v"), Is.EqualTo((float)expected));
    }

    [Test, Parallelizable]
    public void Select_DecimalStringWithTrailingSign_ReturnsNegativeNumber() {
        Dictionary<string, object> structure = new() { ["v"] = "7.5-" };

        Assert.That(JPath.Select<decimal>(structure, "v"), Is.EqualTo(-7.5m));
    }

    [TestCase("1e3", 1000.0)]
    [TestCase("NaN", double.NaN)]
    [TestCase("Infinity", double.PositiveInfinity)]
    [TestCase("-Infinity", double.NegativeInfinity)]
    [Parallelizable]
    public void Select_FloatingPointNotation_ReturnsNumber(string value, double expected) {
        Dictionary<string, object> structure = new() { ["v"] = value };

        Assert.That(JPath.Select<double>(structure, "v"), Is.EqualTo(expected));
        Assert.That(JPath.Select<float>(structure, "v"), Is.EqualTo((float)expected));
    }

    [TestCase("")]
    [TestCase("1e3")]
    [TestCase("1 000")]
    [Parallelizable]
    public void Select_StringWhichIsNoDecimal_Throws(string value) {
        Dictionary<string, object> structure = new() { ["v"] = value };

        Assert.Throws<FormatException>(() => JPath.Select<decimal>(structure, "v"));
    }

    [Test, Parallelizable]
    public void SetCustomConverter_StringToNullableFloat_UsesRegisteredConverter() {
        Pooshit.Json.Json.SetCustomConverter(typeof(string), typeof(float?),
                                             v => (string)v == "custom,float" ? 42f : JPath.Select<float>(new Dictionary<string, object> { ["v"] = v }, "v"));

        Assert.That(Pooshit.Json.Json.Read<float?>("\"custom,float\""), Is.EqualTo(42f));
    }

    [Test, Parallelizable]
    public void SetCustomConverter_StringToNullableDecimal_UsesRegisteredConverter() {
        Pooshit.Json.Json.SetCustomConverter(typeof(string), typeof(decimal?),
                                             v => (string)v == "custom,decimal" ? 42m : JPath.Select<decimal>(new Dictionary<string, object> { ["v"] = v }, "v"));

        Assert.That(Pooshit.Json.Json.Read<decimal?>("\"custom,decimal\""), Is.EqualTo(42m));
    }
}
