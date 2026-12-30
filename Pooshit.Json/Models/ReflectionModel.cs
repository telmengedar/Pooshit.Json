using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Pooshit.Reflection;

namespace Pooshit.Json.Models;

/// <summary>
/// model using regular reflection
/// </summary>
public class ReflectionModel : IModel {
    readonly Lazy<PropertyIndex> index;
    readonly Type modelType;

    /// <summary>
    /// creates a new <see cref="ReflectionModel"/>
    /// </summary>
    /// <param name="modelType">type of model of which to reflect info</param>
    public ReflectionModel(Type modelType) {
        this.modelType = modelType;
        index = new(BuildIndex);
    }

    /// <inheritdoc />
    public IEnumerable<IPropertyInfo> Properties => modelType.GetProperties().Where(p => p.GetIndexParameters().Length == 0).Select(p => new ReflectionProperty(p));

    /// <inheritdoc />
    public IPropertyInfo GetProperty(string jsonName) => index.Value.Find(jsonName);

    PropertyIndex BuildIndex() => new(modelType.GetProperties().Select(p => (
        (IPropertyInfo)new ReflectionProperty(p),
        p.GetIndexParameters().Length == 0 ? p.Name : null,
        (IEnumerable<Attribute>)p.GetCustomAttributes<DataMemberAttribute>())));
}