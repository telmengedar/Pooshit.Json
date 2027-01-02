using System.Linq;
using Json.Tests.Data;
using NUnit.Framework;

namespace Json.Tests;

[TestFixture, Parallelizable]
public class StructureNullArrayTests {

    static T[] ReadBoth<T>(string json) {
        object structure = Pooshit.Json.Json.Read<object>(json);
        return [Pooshit.Json.Json.Read<T>(json), Pooshit.Json.Json.Read<T>(structure)];
    }

    [Test, Parallelizable]
    public void Read_NullOnStringArrayProperty_BothOverloadsSetNull() {
        NullArrayData[] results = ReadBoth<NullArrayData>("{\"tags\":null}");

        Assert.That(results.Select(r => r.Tags), Is.All.Null);
    }

    [Test, Parallelizable]
    public void Read_NullOnIntArrayProperty_BothOverloadsSetNull() {
        NullArrayData[] results = ReadBoth<NullArrayData>("{\"numbers\":null}");

        Assert.That(results.Select(r => r.Numbers), Is.All.Null);
    }

    [Test, Parallelizable]
    public void Read_NullOnByteArrayProperty_BothOverloadsSetNull() {
        NullArrayData[] results = ReadBoth<NullArrayData>("{\"bytes\":null}");

        Assert.That(results.Select(r => r.Bytes), Is.All.Null);
    }

    [Test, Parallelizable]
    public void Read_NullOnClassArrayProperty_BothOverloadsSetNull() {
        NullArrayData[] results = ReadBoth<NullArrayData>("{\"elements\":null}");

        Assert.That(results.Select(r => r.Elements), Is.All.Null);
    }

    [Test, Parallelizable]
    public void Read_NullOnJaggedArrayProperty_BothOverloadsSetNull() {
        NullArrayData[] results = ReadBoth<NullArrayData>("{\"nested\":null}");

        Assert.That(results.Select(r => r.Nested), Is.All.Null);
    }

    [Test, Parallelizable]
    public void Read_NullElementInJaggedArrayProperty_BothOverloadsKeepNullElement() {
        NullArrayData[] results = ReadBoth<NullArrayData>("{\"nested\":[null,[\"a\"]]}");

        Assert.That(results.Select(r => r.Nested), Is.All.EqualTo(new[] { null, new[] { "a" } }));
    }

    [Test, Parallelizable]
    public void Read_NullElementInRootJaggedArray_BothOverloadsKeepNullElement() {
        int[][][] results = ReadBoth<int[][]>("[null,[1]]");

        Assert.That(results, Is.All.EqualTo(new[] { null, new[] { 1 } }));
    }

    [Test, Parallelizable]
    public void Read_NullElementTwoLevelsDeep_BothOverloadsKeepNullElement() {
        string[][][][] results = ReadBoth<string[][][]>("[[null]]");

        Assert.That(results, Is.All.EqualTo(new[] { new string[][] { null } }));
    }

    [Test, Parallelizable]
    public void Read_NonNullArrayProperties_BothOverloadsReadValues() {
        NullArrayData[] results = ReadBoth<NullArrayData>("{\"tags\":[\"a\",null],\"numbers\":[2,3],\"nested\":[[\"b\"],[]]}");

        Assert.That(results.Select(r => r.Tags), Is.All.EqualTo(new[] { "a", null }));
        Assert.That(results.Select(r => r.Numbers), Is.All.EqualTo(new[] { 2, 3 }));
        Assert.That(results.Select(r => r.Nested), Is.All.EqualTo(new[] { new[] { "b" }, new string[0] }));
    }
}
