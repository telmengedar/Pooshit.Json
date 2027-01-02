using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using Pooshit.Json;
using Pooshit.Json.Writer;

namespace Json.Tests;

[TestFixture, Parallelizable]
public class DictionaryKeyTests {

    static JsonOptions Options(string preset) {
        return preset switch {
            "Default" => JsonOptions.Default,
            "Camel" => JsonOptions.Camel,
            "RestApi" => JsonOptions.RestApi,
            "LowerCase" => new() { NamingStrategy = NamingStrategies.LowerCase },
            _ => throw new ArgumentOutOfRangeException(nameof(preset))
        };
    }

    static async Task<string> Write(string path, object data, JsonOptions options) {
        MemoryStream stream = new();
        StringWriter text = new();
        switch (path) {
            case "WriteString":
                return Pooshit.Json.Json.WriteString(data, options);
            case "WriteStringAsync":
                return await Pooshit.Json.Json.WriteStringAsync(data, options);
            case "WriteStream":
                Pooshit.Json.Json.Write(data, stream, options);
                break;
            case "WriteStreamAsync":
                await Pooshit.Json.Json.WriteAsync(data, stream, options);
                break;
            case "WriteTextWriter":
                Pooshit.Json.Json.Write(data, text, options);
                return text.ToString();
            case "WriteTextWriterAsync":
                await Pooshit.Json.Json.WriteAsync(data, text, options);
                return text.ToString();
            case "StreamWriterWriteValue":
                using (JsonStreamWriter writer = new(stream, options))
                    writer.WriteValue(data);
                break;
            case "StreamWriterWriteValueAsync":
                await using (JsonStreamWriter writer = new(stream, options))
                    await writer.WriteValueAsync(data);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(path));
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    [Test, Parallelizable]
    public async Task Write_NestedDictionaries_KeepsKeysAsGiven(
        [Values("WriteString", "WriteStringAsync", "WriteStream", "WriteStreamAsync", "WriteTextWriter", "WriteTextWriterAsync", "StreamWriterWriteValue", "StreamWriterWriteValueAsync")] string path,
        [Values("Default", "Camel", "RestApi", "LowerCase")] string preset) {
        Dictionary<string, object> data = new() {
            ["CustomerId"] = 1,
            ["URL"] = new Dictionary<string, object> { ["Content-Type"] = 2 },
            ["Items"] = new object[] { new Dictionary<string, object> { ["X"] = 3 } }
        };

        string result = await Write(path, data, Options(preset));

        Assert.That(result, Is.EqualTo("{\"CustomerId\":1,\"URL\":{\"Content-Type\":2},\"Items\":[{\"X\":3}]}"));
    }

    [Test, Parallelizable]
    public async Task Write_KeysDifferingOnlyInCase_SurviveRoundTrip(
        [Values("WriteString", "WriteStringAsync")] string path,
        [Values("Default", "Camel", "RestApi", "LowerCase")] string preset) {
        Dictionary<string, object> data = new() {
            ["SKU"] = 1L,
            ["sku"] = 2L
        };

        string result = await Write(path, data, Options(preset));

        Assert.That(Pooshit.Json.Json.Read<Dictionary<string, object>>(result), Is.EquivalentTo(data));
    }

    [Test, Parallelizable]
    public async Task Write_EnumKeys_KeepsMemberNames(
        [Values("WriteString", "WriteStringAsync")] string path) {
        Dictionary<DayOfWeek, int> data = new() {
            [DayOfWeek.Monday] = 1
        };

        string result = await Write(path, data, JsonOptions.RestApi);

        Assert.That(result, Is.EqualTo("{\"Monday\":1}"));
    }

    [Test, Parallelizable]
    public async Task Write_ObjectAsDictionaryValue_NamesPropertiesByStrategy(
        [Values("WriteString", "WriteStringAsync", "StreamWriterWriteValue", "StreamWriterWriteValueAsync")] string path) {
        Dictionary<string, object> data = new() {
            ["Entry"] = new Data.PropertyData { ID = 9, MagicCamel = 32 }
        };

        string result = await Write(path, data, JsonOptions.RestApi);

        Assert.That(result, Is.EqualTo("{\"Entry\":{\"id\":9,\"magicCamel\":32}}"));
    }
}
