using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Pooshit.Json.Helpers;

namespace Pooshit.Json.Extensions {
    
    /// <summary>
    /// extensions for value conversions
    /// </summary>
    public static class ValueExtensions {
        
        /**
         * reads a value from a json structure
         */
        public static object ReadStructureValue(this object value, Type targettype, Func<Exception, Type, object, object> errorHandler=null) {
            return value.ReadStructureValue(targettype, errorHandler, new ReadLocation());
        }

        /// <summary>
        /// reads a value from a json structure at a known location
        /// </summary>
        /// <param name="value">value to read</param>
        /// <param name="targettype">type to read</param>
        /// <param name="errorHandler">handler used to read value if automatic conversion fails, can be null</param>
        /// <param name="location">position of the read</param>
        /// <returns>value read from structure</returns>
        internal static object ReadStructureValue(this object value, Type targettype, Func<Exception, Type, object, object> errorHandler, ReadLocation location) {
            if (targettype.IsInstanceOfType(value))
                return value;
            
            if (value is IDictionary<string, object> dictionary)
                return dictionary.ReadType(targettype, errorHandler, location);

            if (!(value is string) && value is IEnumerable childarray)
                return childarray.ReadArray(targettype, errorHandler, location).Cast<object>().ToArray();

            try {
                return location.Convert(value, targettype);
            }
            catch (Exception e) {
                if (errorHandler == null)
                    throw;

                return errorHandler(e, targettype, value);
            }
        }

    }
}