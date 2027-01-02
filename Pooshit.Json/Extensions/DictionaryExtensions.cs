using System;
using System.Collections;
using System.Collections.Generic;
using Pooshit.Json.Helpers;
using Pooshit.Json.Models;
using Pooshit.Reflection;
using Model = Pooshit.Json.Models.Model;

namespace Pooshit.Json.Extensions;

/// <summary>
/// extension methods for dictionaries
/// </summary>
public static class DictionaryExtensions {
        
    /// <summary>
    /// reads a type from dictionary values
    /// </summary>
    /// <param name="dictionary">dictionary providing values</param>
    /// <param name="type">type to read</param>
    /// <param name="errorHandler">handler used to read value if automatic conversion fails (optional)</param>
    /// <returns>instantiated type filled with values from dictionary</returns>
    public static object ReadType(this IDictionary<string, object> dictionary, Type type, Func<Exception, Type, object, object> errorHandler=null) {
        return dictionary.ReadType(type, errorHandler, new ReadLocation());
    }

    /// <summary>
    /// reads a type from dictionary values at a known location
    /// </summary>
    /// <param name="dictionary">dictionary providing values</param>
    /// <param name="type">type to read</param>
    /// <param name="errorHandler">handler used to read value if automatic conversion fails, can be null</param>
    /// <param name="location">position of the read</param>
    /// <returns>instantiated type filled with values from dictionary</returns>
    internal static object ReadType(this IDictionary<string, object> dictionary, Type type, Func<Exception, Type, object, object> errorHandler, ReadLocation location) {
        if (typeof(IDictionary).IsAssignableFrom(type))
            return dictionary.ReadEntries(type, errorHandler, location);

        object host = location.Create(type);
        IModel typemodel = Model.GetModel(type);
        location.Enter();
        foreach (KeyValuePair<string, object> kvp in dictionary) {
            IPropertyInfo property = typemodel.GetProperty(kvp.Key);
            if (property == null || !property.HasSetter)
                continue;
            location.Member(property.Name);
            if (property.PropertyType.IsArray)
                location.Write(property, host, kvp.Value.ReadValueAsArray(property.PropertyType.GetElementType(), errorHandler, location));
            else location.Write(property, host, kvp.Value.ReadStructureValue(property.PropertyType, errorHandler, location));
        }

        location.Leave();
        return host;
    }

    static object ReadEntries(this IDictionary<string, object> dictionary, Type type, Func<Exception, Type, object, object> errorHandler, ReadLocation location) {
        if (type.IsAssignableFrom(typeof(Dictionary<string, object>)))
            return new Dictionary<string, object>(dictionary);

        if (!type.IsGenericType || typeof(IDictionary<string, object>).IsAssignableFrom(type))
            return location.Convert(dictionary, type);

        Type[] arguments = type.GetGenericArguments();
        IDictionary entries = location.CreateDictionary(type);
        location.Enter();
        foreach (KeyValuePair<string, object> kvp in dictionary) {
            location.Member("{key}");
            object key = location.Convert(kvp.Key, arguments[0]);
            location.Member("*");
            location.Write(entries, key, ReadEntryValue(kvp.Value, arguments[1], errorHandler, location), arguments);
        }

        location.Leave();

        return entries;
    }

    static object ReadEntryValue(object value, Type type, Func<Exception, Type, object, object> errorHandler, ReadLocation location) {
        if (value == null)
            return location.Convert(null, type, true);

        if (type.IsArray && value is IEnumerable elements && !(value is string || value is IDictionary<string, object>))
            return elements.ReadArray(type.GetElementType(), errorHandler, location);

        return value.ReadStructureValue(type, errorHandler, location);
    }
}