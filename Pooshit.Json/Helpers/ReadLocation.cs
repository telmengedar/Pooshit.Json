using System;
using System.Collections;
using System.Reflection;
using System.Text;
using Pooshit.Reflection;

namespace Pooshit.Json.Helpers;

/// <summary>
/// position of a read in its input, and the steps of a read which word their failures without showing input
/// </summary>
class ReadLocation {
    (string Name, int Index)[] levels = Array.Empty<(string, int)>();
    int depth;

    /// <summary>
    /// creates a new <see cref="ReadLocation"/> at the root
    /// </summary>
    public ReadLocation() {
    }

    /// <summary>
    /// creates a new <see cref="ReadLocation"/> at a path written by the caller
    /// </summary>
    /// <param name="path">path shown as it is</param>
    public ReadLocation(string path) {
        levels = [(path, -1)];
        depth = 1;
    }

    /// <summary>
    /// returns to the root
    /// </summary>
    public void Reset() {
        depth = 0;
    }

    /// <summary>
    /// enters an object or array
    /// </summary>
    public void Enter() {
        if (depth == levels.Length)
            Array.Resize(ref levels, depth == 0 ? 4 : depth * 2);
        levels[depth++] = default;
    }

    /// <summary>
    /// leaves the current object or array
    /// </summary>
    public void Leave() {
        --depth;
    }

    /// <summary>
    /// positions at a member of the current object
    /// </summary>
    /// <param name="name">name which holds no input, null for the object itself</param>
    public void Member(string name) {
        levels[depth - 1] = (name, 0);
    }

    /// <summary>
    /// positions at an element of the current array
    /// </summary>
    /// <param name="index">index of element</param>
    public void Element(int index) {
        levels[depth - 1] = (null, index + 1);
    }

    /// <summary>
    /// converts a value using <see cref="Converter"/>
    /// </summary>
    /// <param name="value">value to convert</param>
    /// <param name="targettype">type to convert value to</param>
    /// <param name="allownullonvaluetypes">determines whether null converts to the default of a value type</param>
    /// <returns>converted value</returns>
    public object Convert(object value, Type targettype, bool allownullonvaluetypes = false) {
        try {
            return Converter.Convert(value, targettype, allownullonvaluetypes);
        }
        catch (Exception e) when (e is not OutOfMemoryException) {
            throw Failure(e, Describe(value), targettype);
        }
    }

    /// <summary>
    /// creates the object which takes the members of a json object
    /// </summary>
    /// <param name="type">type to create</param>
    /// <returns>created object</returns>
    public object Create(Type type) {
        try {
            return Activator.CreateInstance(type);
        }
        catch (Exception e) when (e is not (TargetInvocationException or OutOfMemoryException)) {
            throw Failure(e, "an object", type);
        }
    }

    /// <summary>
    /// creates the dictionary which takes the entries of a json object
    /// </summary>
    /// <param name="type">type to create</param>
    /// <returns>created dictionary</returns>
    public IDictionary CreateDictionary(Type type) {
        try {
            return (IDictionary)Activator.CreateInstance(type);
        }
        catch (Exception e) when (e is not (TargetInvocationException or OutOfMemoryException)) {
            throw Failure(e, "an object", type);
        }
    }

    /// <summary>
    /// writes a member
    /// </summary>
    /// <param name="property">member to write</param>
    /// <param name="host">object which has the member</param>
    /// <param name="value">value to write</param>
    public void Write(IPropertyInfo property, object host, object value) {
        try {
            property.SetValue(host, value);
        }
        catch (Exception e) when (e is not TargetInvocationException && !Fits(value, property.PropertyType)) {
            throw Failure(e, Describe(value), property.PropertyType);
        }
    }

    /// <summary>
    /// writes an array element
    /// </summary>
    /// <param name="array">array to fill</param>
    /// <param name="value">value to write</param>
    /// <param name="index">index of element</param>
    public void Write(Array array, object value, int index) {
        try {
            array.SetValue(value, index);
        }
        catch (Exception e) {
            throw Failure(e, Describe(value), array.GetType().GetElementType());
        }
    }

    /// <summary>
    /// writes an entry of a typed dictionary
    /// </summary>
    /// <param name="dictionary">dictionary to fill</param>
    /// <param name="key">key of entry</param>
    /// <param name="value">value of entry</param>
    /// <param name="entrytypes">key type and value type of the dictionary</param>
    public void Write(IDictionary dictionary, object key, object value, Type[] entrytypes) {
        try {
            dictionary[key] = value;
        }
        catch (Exception e) when (!(entrytypes[0].IsInstanceOfType(key) && Fits(value, entrytypes[1]))) {
            if (entrytypes[0].IsInstanceOfType(key))
                throw Failure(e, Describe(value), entrytypes[1]);

            Member("{key}");
            throw Failure(e, Describe(key), entrytypes[0]);
        }
    }

    /// <summary>
    /// casts the result of a read to the type the caller asked for
    /// </summary>
    /// <param name="value">result of the read</param>
    /// <param name="path">path shown if the cast fails</param>
    /// <typeparam name="T">type asked for</typeparam>
    /// <returns>typed result</returns>
    public static T HandOver<T>(object value, string path = "/") {
        try {
            return (T)value;
        }
        catch (Exception e) when (e is InvalidCastException or NullReferenceException) {
            throw new ReadLocation(path).Failure(e, Describe(value), typeof(T));
        }
    }

    /// <summary>
    /// creates the exception which replaces a failure
    /// </summary>
    /// <param name="cause">original failure, of which only the type is kept</param>
    /// <param name="source">description of the source which holds no input</param>
    /// <param name="targettype">type which was to be produced</param>
    /// <returns>exception to throw</returns>
    public Exception Failure(Exception cause, string source, Type targettype) {
        string message = $"Unable to convert {source} to {targettype} at '{this}'";
        return cause switch {
            LibraryHintException => new FormatException($"{message}: {cause.Message}"),
            OverflowException => new OverflowException(message),
            InvalidCastException => new InvalidCastException(message),
            ArgumentOutOfRangeException => new ArgumentOutOfRangeException(null, message),
            ArgumentException => new ArgumentException(message),
            InvalidOperationException => new InvalidOperationException(message),
            NotSupportedException => new NotSupportedException(message),
            MissingMethodException => new MissingMethodException(message),
            FormatException => new FormatException(message),
            _ => new FormatException($"{message} ({cause.GetType().Name})")
        };
    }

    /// <inheritdoc />
    public override string ToString() {
        StringBuilder path = new();
        for (int i = 0; i < depth; ++i) {
            (string name, int index) = levels[i];
            if (index < 0)
                path.Append(name);
            else if (name != null)
                path.Append('/').Append(name);
            else if (index > 0)
                path.Append('[').Append(index - 1).Append(']');
        }

        return path.Length == 0 ? "/" : path.ToString();
    }

    static string Describe(object value) {
        return value switch {
            null => "null",
            Array => "an array",
            _ => value.GetType().Name
        };
    }

    static bool Fits(object value, Type slot) {
        if (value == null)
            return !slot.IsValueType || Nullable.GetUnderlyingType(slot) != null;
        return slot.IsInstanceOfType(value);
    }
}
