using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using Json.Tests.Data;
using NUnit.Framework;
using Pooshit.Json;

namespace Json.Tests;

[TestFixture, Parallelizable, Timeout(10000)]
public class TypeNameConversionTests {

    static string Member(string name) {
        return "{\"type\":" + Pooshit.Json.Json.WriteString(name) + "}";
    }

    static Type ReadMember(string name) {
        return Pooshit.Json.Json.Read<TypeData>(Member(name)).Type;
    }

    static bool IsLoaded(string assemblyname) {
        return AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == assemblyname);
    }

    static void AssertRefused(TestDelegate read, string name) {
        FormatException error = Assert.Throws<FormatException>(read);

        Assert.That(error.Message, Does.Contain("Json.SetCustomConverter"));
        Assert.That(error.Message, Does.Not.Contain(name));
    }

    [TestCase("System.Int32[]")]
    [TestCase("System.Int32[")]
    [TestCase("System.Int32]")]
    [TestCase("System.Int32*")]
    [TestCase("System.Int32&")]
    [TestCase("System.Int32\\")]
    [TestCase("System.Collections.Generic.List`1[System.Int32]")]
    [TestCase("System.Int32[], System.Private.CoreLib")]
    [Parallelizable]
    public void Read_ConstructedTypeName_ThrowsFormatException(string name) {
        AssertRefused(() => ReadMember(name), name);
    }

    [TestCase("System.Int32", typeof(int))]
    [TestCase("System.Environment+SpecialFolder", typeof(Environment.SpecialFolder))]
    [TestCase("Pooshit.Json.JsonOptions", typeof(JsonOptions))]
    [TestCase("System.Int32, System.Private.CoreLib", typeof(int))]
    [TestCase("System.Int32, system.private.corelib, Version=0.0.0.1, Culture=neutral, PublicKeyToken=0000000000000000", typeof(int))]
    [TestCase("Json.Tests.Data.TypeData, Json.Tests", typeof(TypeData))]
    [TestCase("System.Int32, System.Private.CoreLib ", typeof(int))]
    [Parallelizable]
    public void Read_PlainNameOfLoadedType_ReturnsType(string name, Type expected) {
        Assert.That(ReadMember(name), Is.EqualTo(expected));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase(", System.Private.CoreLib")]
    [TestCase("No.Such.Type")]
    [TestCase("Json.Tests.Data.TypeData")]
    [TestCase("No.Such.Type, Json.Tests")]
    [TestCase("System.Int32, Json.Tests")]
    [TestCase("Pooshit.Json.JsonOptions, Json.Tests")]
    [Parallelizable]
    public void Read_NameWithoutMatchingType_ReturnsNull(string name) {
        Assert.That(ReadMember(name), Is.Null);
    }

    [TestCase("System.Int32, ")]
    [TestCase("System.Int32, System.Int32=1")]
    [Parallelizable]
    public void Read_UnusableAssemblyName_ThrowsFormatException(string name) {
        AssertRefused(() => ReadMember(name), name);
    }

    [Test, Parallelizable]
    public void Read_AssemblyNotLoaded_ThrowsFormatExceptionWithoutLoadingIt() {
        const string Name = "System.Net.Mail.MailMessage, System.Net.Mail";
        Assert.That(IsLoaded("System.Net.Mail"), Is.False);

        AssertRefused(() => ReadMember(Name), Name);

        Assert.That(IsLoaded("System.Net.Mail"), Is.False);
    }

    [Test, Parallelizable]
    public void Read_MissingAssembly_ThrowsFormatExceptionWithoutResolvingIt() {
        const string Name = "No.Such.Type, NoSuchAssembly47376";
        List<string> requested = [];
        ResolveEventHandler record = (_, arguments) => {
            if (arguments.Name.StartsWith("NoSuchAssembly47376"))
                requested.Add(arguments.Name);
            return null;
        };

        AppDomain.CurrentDomain.AssemblyResolve += record;
        try {
            AssertRefused(() => ReadMember(Name), Name);
        }
        finally {
            AppDomain.CurrentDomain.AssemblyResolve -= record;
        }

        Assert.That(requested, Is.Empty);
    }

    [Test, Parallelizable]
    public void Read_HostileTypeName_ThrowsFormatException() {
        string ranks = "System.Int32" + string.Concat(Enumerable.Repeat("[]", 5000));
        string nested = string.Concat(Enumerable.Repeat("System.Nullable`1[[", 100000))
                        + "System.Int32"
                        + string.Concat(Enumerable.Repeat("]]", 100000));

        Assert.Throws<FormatException>(() => ReadMember(ranks));
        Assert.Throws<FormatException>(() => ReadMember(nested));
    }

    [Test, Parallelizable]
    public void Read_RefusedNameAsRoot_ThrowsFormatException() {
        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read<Type>("\"System.Int32[]\""));
    }

    [Test, Parallelizable]
    public void Read_RefusedNameAsArrayElement_ThrowsFormatException() {
        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read<Type[]>("[\"System.Int32[]\"]"));
    }

    [Test, Parallelizable]
    public void Read_RefusedNameAsDictionaryKey_ThrowsFormatException() {
        Assert.Throws<FormatException>(() => Pooshit.Json.Json.Read<Dictionary<Type, int>>("{\"System.Int32[]\":1}"));
    }

    [Test, Parallelizable]
    public void ReadAsync_RefusedNameFromStream_ThrowsFormatException() {
        MemoryStream stream = new(Encoding.UTF8.GetBytes(Member("System.Int32[]")));

        Assert.ThrowsAsync<FormatException>(() => Pooshit.Json.Json.ReadAsync<TypeData>(stream));
    }

    [Test, Parallelizable]
    public void SetCustomConverter_StringToType_ReplacesTypeNameLookup() {
        AssemblyLoadContext isolated = new("typeconverter", true);
        Type json = isolated.LoadFromAssemblyPath(typeof(Pooshit.Json.Json).Assembly.Location).GetType("Pooshit.Json.Json", true);
        Func<object, object> converter = _ => typeof(Guid);

        json.GetMethod("SetCustomConverter").Invoke(null, [typeof(string), typeof(Type), converter]);
        object result = json.GetMethod("Read", [typeof(Type), typeof(string)]).Invoke(null, [typeof(Type), "\"System.Int32[]\""]);

        Assert.That(result, Is.EqualTo(typeof(Guid)));
    }
}
