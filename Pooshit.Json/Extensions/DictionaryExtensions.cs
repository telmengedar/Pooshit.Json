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
        if (typeof(IDictionary).IsAssignableFrom(type))
            return dictionary.ReadEntries(type, errorHandler);

        object host = Activator.CreateInstance(type);
        IModel typemodel = Model.GetModel(type);
        foreach (KeyValuePair<string, object> kvp in dictionary) {
            IPropertyInfo property = typemodel.GetProperty(kvp.Key);
            if (property == null || !property.HasSetter)
                continue;
            if (property.PropertyType.IsArray)
                property.SetValue(host, kvp.Value.ReadValueAsArray(property.PropertyType.GetElementType(), errorHandler));
            else property.SetValue(host, kvp.Value.ReadStructureValue(property.PropertyType, errorHandler));
        }

        return host;
    }

    static object ReadEntries(this IDictionary<string, object> dictionary, Type type, Func<Exception, Type, object, object> errorHandler) {
        if (type.IsAssignableFrom(typeof(Dictionary<string, object>)))
            return new Dictionary<string, object>(dictionary);

        if (!type.IsGenericType || typeof(IDictionary<string, object>).IsAssignableFrom(type))
            return Converter.Convert(dictionary, type);

        Type[] arguments = type.GetGenericArguments();
        IDictionary entries = (IDictionary)Activator.CreateInstance(type);
        foreach (KeyValuePair<string, object> kvp in dictionary)
            entries[Converter.Convert(kvp.Key, arguments[0])] = ReadEntryValue(kvp.Value, arguments[1], errorHandler);

        return entries;
    }

    static object ReadEntryValue(object value, Type type, Func<Exception, Type, object, object> errorHandler) {
        if (value == null)
            return Converter.Convert(null, type, true);

        if (type.IsArray && value is IEnumerable elements && !(value is string || value is IDictionary<string, object>))
            return elements.ReadArray(type.GetElementType(), errorHandler);

        return value.ReadStructureValue(type, errorHandler);
    }
}