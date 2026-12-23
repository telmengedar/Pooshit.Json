using System;
using System.Threading.Tasks;

namespace Pooshit.Json.Reader;

/// <summary>
/// reads json data and deserializes it
/// </summary>
public interface IJsonReader {

    /// <summary>
    /// reads one value from json data and converts it to a type, leaving whatever follows the value unread
    /// </summary>
    /// <param name="type">type to convert data to</param>
    /// <param name="reader">reader used to retrieve json data</param>
    /// <returns>object data read from json</returns>
    object Read(Type type, IDataReader reader);

    /// <summary>
    /// reads one value from json data and converts it to a type, leaving whatever follows the value unread
    /// </summary>
    /// <param name="type">type to convert data to</param>
    /// <param name="reader">reader used to retrieve json data</param>
    /// <returns>object data read from json</returns>
    Task<object> ReadAsync(Type type, IDataReader reader);
}