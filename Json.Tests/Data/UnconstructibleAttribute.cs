using System;

namespace Json.Tests.Data;

public class UnconstructibleAttribute : Attribute {

    public UnconstructibleAttribute() => throw new InvalidOperationException();
}
