using System;
using System.Collections.Generic;
using System.Linq;
using Pooshit.Reflection;

namespace Pooshit.Json.Models;

/// <summary>
/// data model from source generator
/// </summary>
public class SourceGenModel : IModel {
    readonly Lazy<PropertyIndex> index;
    readonly Pooshit.Reflection.Model reflectedModel;

    /// <summary>
    /// creates a new <see cref="Model"/>
    /// </summary>
    /// <param name="reflectedModel">model with reflected data</param>
    public SourceGenModel(Pooshit.Reflection.Model reflectedModel) {
        this.reflectedModel = reflectedModel;
        index = new(() => new(reflectedModel.Properties.Select(p => (p, p.Name, (IEnumerable<Attribute>)p.Attributes))));
    }

    /// <inheritdoc />
    public IEnumerable<IPropertyInfo> Properties => reflectedModel.Properties;

    /// <inheritdoc />
    public IPropertyInfo GetProperty(string jsonName) => index.Value.Find(jsonName);
}