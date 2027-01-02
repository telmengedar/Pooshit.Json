using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Pooshit.Json.Models;
using Pooshit.Reflection;
using Model = Pooshit.Json.Models.Model;

namespace Pooshit.Json.Extensions;

/// <summary>
/// extension methods for objects to be written
/// </summary>
static class ObjectExtensions {

    /// <summary>
    /// get the members of an object to write with their names in json
    /// </summary>
    /// <param name="data">object to write</param>
    /// <param name="options">options of the writer</param>
    /// <returns>names and values of the members, values being read while enumerating</returns>
    public static IEnumerable<(string, object)> GetJsonMembers(this object data, JsonOptions options) {
        foreach (IPropertyInfo property in Model.GetModel(data.GetType()).Properties) {
            if (!property.HasGetter || property.Attributes.Any(a => a is IgnoreDataMemberAttribute))
                continue;
            if (!property.HasSetter && property.Attributes.All(a => a is not JsonWriteAttribute))
                continue;

            object value = property.GetValue(data);
            if (value == null && options.ExcludeNullProperties)
                continue;

            DataMemberAttribute dataMember = property.Attributes.FirstOrDefault(a => a is DataMemberAttribute) as DataMemberAttribute;
            yield return (dataMember?.Name ?? options.NamingStrategy.GenerateName(property.Name), value);
        }
    }
}
