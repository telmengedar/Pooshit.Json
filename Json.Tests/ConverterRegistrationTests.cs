using System;
using System.Collections.Generic;
using NUnit.Framework;
using Pooshit.Json;

namespace Json.Tests;

[TestFixture, Parallelizable]
public class ConverterRegistrationTests {

    [Test, Parallelizable]
    public void SetCustomConverter_PairWithBuiltInEntry_ReplacesBuiltInConversion() {
        TimeSpan marker = TimeSpan.FromTicks(36605);
        Pooshit.Json.Json.SetCustomConverter(typeof(TimeSpan), typeof(long),
                                             v => (TimeSpan)v == marker ? 42L : ((TimeSpan)v).Ticks);

        long result = JPath.Select<long>(new Dictionary<string, object> { ["v"] = marker }, "v");

        Assert.That(result, Is.EqualTo(42L));
    }
}
