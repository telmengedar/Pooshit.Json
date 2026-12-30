using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Pooshit.Reflection;

namespace Pooshit.Json.Models;

/// <summary>
/// immutable lookup of the properties of a type by their json names
/// </summary>
class PropertyIndex {
    readonly List<IPropertyInfo> properties = [];
    readonly Dictionary<string, int> names = new(StringComparer.InvariantCultureIgnoreCase);
    readonly Dictionary<string, int> dataMemberNames = new(StringComparer.Ordinal);
    readonly Dictionary<string, int> asciiNames;

    /// <summary>
    /// creates a new <see cref="PropertyIndex"/>
    /// </summary>
    /// <param name="entries">properties in declaration order, with a null name for properties which are only reachable by data member name</param>
    public PropertyIndex(IEnumerable<(IPropertyInfo Property, string Name, IEnumerable<Attribute> Attributes)> entries) {
        foreach ((IPropertyInfo property, string name, IEnumerable<Attribute> attributes) in entries) {
            if (name != null && !names.ContainsKey(name))
                names.Add(name, properties.Count);

            foreach (DataMemberAttribute dataMember in attributes.OfType<DataMemberAttribute>()) {
                if (dataMember.Name != null && !dataMemberNames.ContainsKey(dataMember.Name))
                    dataMemberNames.Add(dataMember.Name, properties.Count);
            }

            properties.Add(property);
        }

        if (names.Keys.All(IsPrintableAscii))
            asciiNames = names.ToDictionary(n => n.Key, n => n.Value, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// get the property a json name binds to
    /// </summary>
    /// <param name="jsonName">name of property in json</param>
    /// <returns>first property matching the name, null if no property matches</returns>
    public IPropertyInfo Find(string jsonName) {
        int position = dataMemberNames.TryGetValue(jsonName, out int dataMember) ? dataMember : properties.Count;
        Dictionary<string, int> byName = asciiNames != null && IsPrintableAscii(jsonName) ? asciiNames : names;
        if (byName.TryGetValue(jsonName, out int named) && named < position)
            position = named;
        return position < properties.Count ? properties[position] : null;
    }

    static bool IsPrintableAscii(string name) {
        foreach (char character in name) {
            if (character < ' ' || character > '~')
                return false;
        }

        return true;
    }
}
