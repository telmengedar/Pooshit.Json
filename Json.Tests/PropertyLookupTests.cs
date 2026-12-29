using System;
using System.Runtime.CompilerServices;
using Json.Tests.Data;
using NUnit.Framework;
using Pooshit.Json.Models;
using Pooshit.Reflection;

namespace Json.Tests;

[TestFixture, Parallelizable]
public class PropertyLookupTests {

    static IModel CreateModel(bool sourceGenerated, Type type) {
        if (sourceGenerated)
            return new SourceGenModel(Reflection.GetModel(type));
        return new ReflectionModel(type);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeakReference LookupFreshName(IModel model, string template, string expected) {
        string name = new(template.ToCharArray());
        Assert.That(model.GetProperty(name)?.Name, Is.EqualTo(expected));
        return new(name);
    }

    [Test, Parallelizable]
    [Description("A name sent by a caller must stay collectable after the lookup, whether it binds or not.")]
    public void GetProperty_CallerSuppliedName_IsNotRetained([Values] bool sourceGenerated,
                                                             [Values("__unknown__:", "lONG:Long", "Lo\u00ADng:Long")] string lookup) {
        string[] parts = lookup.Split(':');
        IModel model = CreateModel(sourceGenerated, typeof(TestData));
        WeakReference name = LookupFreshName(model, parts[0], parts[1] == "" ? null : parts[1]);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.That(name.IsAlive, Is.False);
        GC.KeepAlive(model);
    }

    [Test, Parallelizable]
    public void GetProperty_OtherSpellingOfPropertyName_ReturnsProperty([Values] bool sourceGenerated,
                                                                        [Values("Long", "long", "LONG", "lOnG", "Lo\u00ADng")] string name) {
        IModel model = CreateModel(sourceGenerated, typeof(TestData));

        IPropertyInfo property = model.GetProperty(name);

        Assert.That(property?.Name, Is.EqualTo("Long"));
    }

    [Test, Parallelizable]
    public void GetProperty_TypeWithNonAsciiName_ReturnsProperty([Values] bool sourceGenerated,
                                                                 [Values("Größe:Größe", "GRÖßE:Größe", "Gro\u0308ße:Größe", "ID:Id")] string lookup) {
        string[] parts = lookup.Split(':');
        IModel model = CreateModel(sourceGenerated, typeof(UmlautData));

        IPropertyInfo property = model.GetProperty(parts[0]);

        Assert.That(property?.Name, Is.EqualTo(parts[1]));
    }

    [Test, Parallelizable]
    [Description("The first declared property matching by name or data member name wins, and data member names are case sensitive.")]
    public void GetProperty_CollidingNames_ReturnsFirstDeclaredMatch([Values] bool sourceGenerated,
                                                                    [Values("second:First", "Second:Second", "SECOND:Second", "third:Third", "Third:Third", "Fourth:Fourth")] string lookup) {
        string[] parts = lookup.Split(':');
        IModel model = CreateModel(sourceGenerated, typeof(NameCollisionData));

        IPropertyInfo property = model.GetProperty(parts[0]);

        Assert.That(property?.Name, Is.EqualTo(parts[1]));
    }

    [Test, Parallelizable]
    public void GetProperty_NamesDifferingOnlyInCase_ReturnsFirstDeclared([Values] bool sourceGenerated,
                                                                          [Values("Value", "value", "VALUE")] string name) {
        IModel model = CreateModel(sourceGenerated, typeof(CaseCollisionData));

        IPropertyInfo property = model.GetProperty(name);

        Assert.That(property?.Name, Is.EqualTo("Value"));
    }

    [Test, Parallelizable]
    public void GetProperty_ShadowedProperty_ReturnsDeclaringTypeProperty() {
        ReflectionModel model = new(typeof(ShadowingData));

        IPropertyInfo property = model.GetProperty("value");

        Assert.That(property?.PropertyType, Is.EqualTo(typeof(int)));
    }

    [Test, Parallelizable]
    public void GetProperty_SharedDataMemberName_ReturnsFirstDeclared([Values] bool sourceGenerated) {
        IModel model = CreateModel(sourceGenerated, typeof(SharedDataMemberNameData));

        IPropertyInfo property = model.GetProperty("shared");

        Assert.That(property?.Name, Is.EqualTo("First"));
    }

    [Test, Parallelizable]
    public void GetProperty_DataMemberWithoutName_ReturnsProperty([Values] bool sourceGenerated) {
        IModel model = CreateModel(sourceGenerated, typeof(UnnamedDataMemberData));

        IPropertyInfo property = model.GetProperty("value");

        Assert.That(property?.Name, Is.EqualTo("Value"));
    }

    [Test, Parallelizable]
    [Description("Control characters are ignored by culture comparison, so such a key must not take the ordinal lookup.")]
    public void GetProperty_KeyWithControlCharacter_ReturnsProperty([Values] bool sourceGenerated,
                                                                    [Values("Lo\u0000ng", "Lo\u007Fng")] string name) {
        IModel model = CreateModel(sourceGenerated, typeof(TestData));

        IPropertyInfo property = model.GetProperty(name);

        Assert.That(property?.Name, Is.EqualTo("Long"));
    }

    [Test, Parallelizable]
    [Description("The kelvin sign equals K only by culture comparison, so such a type must not use the ordinal lookup.")]
    public void GetProperty_AsciiKeyForNonAsciiName_ReturnsProperty([Values] bool sourceGenerated) {
        IModel model = CreateModel(sourceGenerated, typeof(KelvinData));

        IPropertyInfo property = model.GetProperty("kelvin");

        Assert.That(property?.Name, Is.EqualTo("\u212Aelvin"));
    }

    [Test, Parallelizable]
    [Description("An attribute other than DataMember must not be constructed by the lookup.")]
    public void GetProperty_UnconstructibleAttribute_ReturnsProperty([Values("First", "Second")] string name) {
        ReflectionModel model = new(typeof(UnconstructibleAttributeData));

        IPropertyInfo property = model.GetProperty(name);

        Assert.That(property?.Name, Is.EqualTo(name));
    }

    [Test, Parallelizable]
    public void GetProperty_IndexerName_ReturnsNull() {
        ReflectionModel model = new(typeof(PlainDataWithGetOnlyIndexer));

        IPropertyInfo property = model.GetProperty("item");

        Assert.That(property, Is.Null);
    }
}
