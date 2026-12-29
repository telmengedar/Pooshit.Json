using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Pooshit.Json.Helpers;
using Pooshit.Json.Models;
using Pooshit.Json.Tokens;
using Pooshit.Reflection;
using IDictionary = System.Collections.IDictionary;
using Model = Pooshit.Json.Models.Model;

namespace Pooshit.Json.Reader;

/// <inheritdoc />
public class JsonReader : IJsonReader {
    const char eof = '\0';
    const char Closed = '"';
    const char Nothing = ':';
    const int MaxDepth = 64;
    readonly StringBuilder buffer=new();
    readonly char[] unicodebuffer=new char[4];

    /// <inheritdoc />
    public object Read(Type type, IDataReader reader) {
        char state = eof;
        return Converter.Convert(Read(type, reader, ref state, 0), type, true);
    }

    public async Task<object> ReadAsync(Type type, IDataReader reader) {
        AsyncState state = new() {
                                     State = eof
                                 };

        return Converter.Convert(await ReadAsync(type, reader, state, 0), type, true);
    }

    internal object Read(Type type, IDataReader reader, ref char state, int depth, char alternative = eof) {
        state = reader.ReadCharacter();
        while (char.IsWhiteSpace(state))
            state = reader.ReadCharacter();

        switch (state) {
            case eof:
                if (alternative != eof)
                    throw InputEnded();
                return null;
            case '{':
                if (alternative == '}')
                    throw Unexpected(state);
                return ReadObject(type, reader, ref state, Descend(depth));
            case '[':
                if (type == typeof(object))
                    return ReadArray(typeof(object), reader, ref state, Descend(depth));
                if (!type.IsArray)
                    throw new FormatException("Trying to read array value to non array result type");
                return ReadArray(type.GetElementType(), reader, ref state, Descend(depth));
            case '\"':
                return ReadString(reader, ref state);
            case ']':
            case '}':
                if (state != alternative)
                    throw Unexpected(state);
                return new NoData();
            default:
                if (alternative == '}')
                    throw Unexpected(state);
                return ReadValue(state, type, reader, ref state);
        }
    }

    internal async Task<object> ReadAsync(Type type, IDataReader reader, AsyncState state, int depth, char alternative = eof) {
        state.State = await reader.ReadCharacterAsync();
        while (char.IsWhiteSpace(state.State))
            state.State = await reader.ReadCharacterAsync();

        switch (state.State) {
            case eof:
                if (alternative != eof)
                    throw InputEnded();
                return null;
            case '{':
                if (alternative == '}')
                    throw Unexpected(state.State);
                return await ReadObjectAsync(type, reader, state, Descend(depth));
            case '[':
                if (type == typeof(object))
                    return await ReadArrayAsync(typeof(object), reader, state, Descend(depth));
                if (!type.IsArray)
                    throw new FormatException("Trying to read array value to non array result type");
                return await ReadArrayAsync(type.GetElementType(), reader, state, Descend(depth));
            case '\"':
                return await ReadStringAsync(reader, state);
            case ']':
            case '}':
                if (state.State != alternative)
                    throw Unexpected(state.State);
                return new NoData();
            default:
                if (alternative == '}')
                    throw Unexpected(state.State);
                return await ReadValueAsync(type, reader, state);
        }
    }

    static FormatException InputEnded() {
        return new("Json input ended before the value was complete");
    }

    static FormatException Unexpected(char character) {
        return new($"Unexpected character '{character}' in json");
    }

    static int Descend(int depth) {
        if (depth == MaxDepth)
            throw new FormatException($"Json is nested deeper than {MaxDepth} levels");
        return depth + 1;
    }

    void ReadSeparator(IDataReader reader, ref char state, char expected, char alternative) {
        if (state == Closed || char.IsWhiteSpace(state)) {
            state = reader.ReadCharacter();
            while (char.IsWhiteSpace(state))
                state = reader.ReadCharacter();
        }

        if (state == expected || state == alternative)
            return;

        if (state == eof)
            throw InputEnded();
        throw Unexpected(state);
    }

    async Task ReadSeparatorAsync(IDataReader reader, AsyncState state, char expected, char alternative) {
        if (state.State == Closed || char.IsWhiteSpace(state.State)) {
            state.State = await reader.ReadCharacterAsync();
            while (char.IsWhiteSpace(state.State))
                state.State = await reader.ReadCharacterAsync();
        }

        if (state.State == expected || state.State == alternative)
            return;

        if (state.State == eof)
            throw InputEnded();
        throw Unexpected(state.State);
    }

    object ReadObject(Type type, IDataReader reader, ref char state, int depth) {
        if (type == typeof(object) || typeof(IDictionary).IsAssignableFrom(type) || (type.IsGenericType && typeof(IDictionary<,>).IsAssignableFrom(type.GetGenericTypeDefinition())))  {
            if (type.IsGenericType && !typeof(IDictionary<string, object>).IsAssignableFrom(type)) {
                Type[] arguments = type.GetGenericArguments();
                IDictionary dictionary = (IDictionary)Activator.CreateInstance(type);
                
                do {
                    object key = Read(typeof(string), reader, ref state, depth, '}');
                    if (key is NoData)
                        break;

                    key = Converter.Convert(key, arguments[0]);

                    ReadSeparator(reader, ref state, ':', ':');

                    object value = Read(arguments[1], reader, ref state, depth, Nothing);
                    
                    if(!typeof(IDictionary).IsAssignableFrom(arguments[1]) && !(arguments[1].IsGenericType && arguments[1].GetGenericTypeDefinition()==typeof(IDictionary<,>)))
                        value = Converter.Convert(value, arguments[1], true);
                    
                    dictionary[key] = value;

                    ReadSeparator(reader, ref state, ',', '}');
                } while (state != '}');

                state = Closed;
                return dictionary;

            }
            else {
                Dictionary<string, object> dictionary = new();

                do {
                    object key = Read(typeof(string), reader, ref state, depth, '}');
                    if (key is NoData)
                        break;

                    ReadSeparator(reader, ref state, ':', ':');

                    object value = Read(typeof(object), reader, ref state, depth, Nothing);

                    dictionary[key.ToString()] = value;

                    ReadSeparator(reader, ref state, ',', '}');
                } while (state != '}');

                state = Closed;
                return dictionary;
            }
        }

        IModel model = Model.GetModel(type);
        object result = Activator.CreateInstance(type);
            
        do {
            object key = Read(typeof(string), reader, ref state, depth, '}');
            if (key is NoData)
                break;
                
            ReadSeparator(reader, ref state, ':', ':');

            IPropertyInfo property = model.GetProperty(key.ToString());
            if (property == null || !property.HasSetter) {
                Read(typeof(object), reader, ref state, depth, Nothing);
            }
            else{
                object value = Read(property.PropertyType, reader, ref state, depth, Nothing);
                if (value != null && value.GetType() != property.PropertyType)
                    value = Converter.Convert(value, property.PropertyType, true);
                property.SetValue(result, value);
            }

            ReadSeparator(reader, ref state, ',', '}');
        } while (state != '}');

        state = Closed;
        return result;
    }

    async Task<object> ReadObjectAsync(Type type, IDataReader reader, AsyncState state, int depth) {
        if (type == typeof(object) || typeof(IDictionary).IsAssignableFrom(type) || (type.IsGenericType && typeof(IDictionary<,>).IsAssignableFrom(type.GetGenericTypeDefinition())))  {
            if (type.IsGenericType && !typeof(IDictionary<string, object>).IsAssignableFrom(type)) {
                Type[] arguments = type.GetGenericArguments();
                IDictionary dictionary = (IDictionary)Activator.CreateInstance(type);
                
                do {
                    object key = await ReadAsync(typeof(string), reader, state, depth, '}');
                    if (key is NoData)
                        break;

                    key = Converter.Convert(key, arguments[0]);

                    await ReadSeparatorAsync(reader, state, ':', ':');

                    object value = await ReadAsync(arguments[1], reader, state, depth, Nothing);
                    
                    if(!typeof(IDictionary).IsAssignableFrom(arguments[1]) && !(arguments[1].IsGenericType && arguments[1].GetGenericTypeDefinition()==typeof(IDictionary<,>)))
                        value = Converter.Convert(value, arguments[1], true);
                    
                    dictionary[key] = value;

                    await ReadSeparatorAsync(reader, state, ',', '}');
                } while (state.State != '}');

                state.State = Closed;
                return dictionary;

            }
            else {
                Dictionary<string, object> dictionary = new();

                do {
                    object key = await ReadAsync(typeof(string), reader, state, depth, '}');
                    if (key is NoData)
                        break;

                    await ReadSeparatorAsync(reader, state, ':', ':');

                    object value = await ReadAsync(typeof(object), reader, state, depth, Nothing);

                    dictionary[key.ToString()] = value;

                    await ReadSeparatorAsync(reader, state, ',', '}');
                } while (state.State != '}');

                state.State = Closed;
                return dictionary;
            }
        }

        IModel model = Model.GetModel(type);
        object result = Activator.CreateInstance(type);
            
        do {
            object key = await ReadAsync(typeof(string), reader, state, depth, '}');
            if (key is NoData)
                break;
                
            await ReadSeparatorAsync(reader, state, ':', ':');

            IPropertyInfo property = model.GetProperty(key.ToString());
            if (property == null || !property.HasSetter) {
                await ReadAsync(typeof(object), reader, state, depth, Nothing);
            }
            else{
                object value = await ReadAsync(property.PropertyType, reader, state, depth, Nothing);
                if (value != null && value.GetType() != property.PropertyType)
                    value = Converter.Convert(value, property.PropertyType, true);
                property.SetValue(result, value);
            }

            await ReadSeparatorAsync(reader, state, ',', '}');
        } while (state.State != '}');

        state.State = Closed;
        return result;
    }

    Array ReadArray(Type elementtype, IDataReader reader, ref char state, int depth) {
        List<object> items= [];
        do {
            object item = Read(elementtype, reader, ref state, depth, ']');
            if (item is NoData)
                break;
                
            items.Add(item);
            ReadSeparator(reader, ref state, ',', ']');
        } while (state != ']');

        Array result = Array.CreateInstance(elementtype, items.Count);
        for (int i = 0; i < items.Count; ++i) {
            object item = items[i];
            if (item != null && item.GetType() != elementtype)
                item = Converter.Convert(item, elementtype, true);
            result.SetValue(item, i);
        }

        state = Closed;
        return result;
    }

    async Task<Array> ReadArrayAsync(Type elementtype, IDataReader reader, AsyncState state, int depth) {
        List<object> items= [];
        do {
            object item = await ReadAsync(elementtype, reader, state, depth, ']');
            if (item is NoData)
                break;
                
            items.Add(item);
            await ReadSeparatorAsync(reader, state, ',', ']');
        } while (state.State != ']');

        Array result = Array.CreateInstance(elementtype, items.Count);
        for (int i = 0; i < items.Count; ++i) {
            object item = items[i];
            if (item != null && item.GetType() != elementtype)
                item = Converter.Convert(item, elementtype, true);
            result.SetValue(item, i);
        }

        state.State = Closed;
        return result;
    }

    string ReadString(IDataReader reader, ref char state) {
        buffer.Length = 0;
        do {
            state = reader.ReadCharacter();
            switch (state) {
                case '"':
                    break;
                case '\\':
                    state = reader.ReadCharacter();
                    switch (state) {
                        case eof:
                            break;
                        case 'b':
                            buffer.Append('\b');
                            break;
                        case 'f':
                            buffer.Append('\f');
                            break;
                        case 't':
                            buffer.Append('\t');
                            break;
                        case 'r':
                            buffer.Append('\r');
                            break;
                        case 'n':
                            buffer.Append('\n');
                            break;
                        case 'u':
                            unicodebuffer[3] = eof;
                            reader.ReadCharacters(unicodebuffer);
                            if (unicodebuffer[3] == eof)
                                throw InputEnded();
                            buffer.Append((char) int.Parse(new(unicodebuffer), NumberStyles.HexNumber));
                            break;
                        case '\"':
                            buffer.Append(state);
                            state = '\\';
                            break;
                        default:
                            buffer.Append(state);
                            break;
                    }
                    break;
                default:
                    buffer.Append(state);
                    break;
            }
        } while (state != eof && state != '"');

        if (state == eof)
            throw InputEnded();

        return buffer.ToString();
    }

    async Task<string> ReadStringAsync(IDataReader reader, AsyncState state) {
        buffer.Length = 0;
        do {
            state.State = await reader.ReadCharacterAsync();
            switch (state.State) {
                case '"':
                    break;
                case '\\':
                    state.State = await reader.ReadCharacterAsync();
                    switch (state.State) {
                        case eof:
                            break;
                        case 'b':
                            buffer.Append('\b');
                            break;
                        case 'f':
                            buffer.Append('\f');
                            break;
                        case 't':
                            buffer.Append('\t');
                            break;
                        case 'r':
                            buffer.Append('\r');
                            break;
                        case 'n':
                            buffer.Append('\n');
                            break;
                        case 'u':
                            unicodebuffer[3] = eof;
                            await reader.ReadCharactersAsync(unicodebuffer, unicodebuffer.Length);
                            if (unicodebuffer[3] == eof)
                                throw InputEnded();
                            buffer.Append((char) int.Parse(new(unicodebuffer), NumberStyles.HexNumber));
                            break;
                        case '\"':
                            buffer.Append(state.State);
                            state.State = '\\';
                            break;
                        default:
                            buffer.Append(state.State);
                            break;
                    }
                    break;
                default:
                    buffer.Append(state.State);
                    break;
            }
        } while (state.State != eof && state.State != '"');

        if (state.State == eof)
            throw InputEnded();

        return buffer.ToString();
    }

    object ReadValue(char firstcharacter, Type type, IDataReader reader, ref char state) {
        buffer.Length = 0;
        buffer.Append(firstcharacter);
            
        do {
            state = reader.ReadCharacter();
            if (state is '}' or ']' or ',' or eof || char.IsWhiteSpace(state))
                break;
                
            buffer.Append(state);
        } while (state != eof);
            
        string value = buffer.ToString();
        if (state == eof && value[value.Length - 1] == '.')
            throw InputEnded();

        object typedvalue = value switch {
                                "null" => null,
                                "true" => true,
                                "false" => false,
                                _ => ToValue(value)
                            };

        if (type == typeof(double) && typedvalue == null)
            return double.NaN;
        if (type != typeof(object))
            typedvalue = Converter.Convert(typedvalue, type, true);
        return typedvalue;
    }

    object ToValue(string data) {
        if (data.All(c => char.IsDigit(c) || c == '-'))
            return long.Parse(data, CultureInfo.InvariantCulture);

        return double.Parse(data, CultureInfo.InvariantCulture);
    }

    async Task<object> ReadValueAsync(Type type, IDataReader reader, AsyncState state) {
        buffer.Length = 0;
        buffer.Append(state.State);
            
        do {
            state.State = await reader.ReadCharacterAsync();
            if (state.State is '}' or ']' or ',' or eof || char.IsWhiteSpace(state.State))
                break;
                
            buffer.Append(state.State);
        } while (state.State != eof);
            
        string value = buffer.ToString();
        if (state.State == eof && value[value.Length - 1] == '.')
            throw InputEnded();

        object typedvalue = value switch {
                                "null" => null,
                                "true" => true,
                                "false" => false,
                                _ => ToValue(value)
                            };

        if (type == typeof(double) && typedvalue == null)
            return double.NaN;
        if (type != typeof(object))
            typedvalue = Converter.Convert(typedvalue, type, true);
        return typedvalue;
    }

}