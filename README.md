# NighlyCode.Json

Minimalistic Library used to write values and objects to json and read json data.

## Usage

### Write Json String

```
string json=Json.WriteString(<data>);
```

### Write Json to Stream

```
Json.Write(<data>,<stream>);
```

### Read Json to basic structures
The following code reads a json string or json data in a stream and converts it to framework structures.
Objects are read as **Dictionary<string,object>**, Arrays as **List** and values as string, double, long, boolean or null.

```
object data=Json.Read(<string|stream>)
```

### Read Json to a specific type
The following code reads a json string or json data and converts it to the specified type.

```
object data=Json.Read(<type>, <string|stream>)
```
```
object data=Json.Read<T>(<string|stream>)
```

### Complete documents
**Json.Read** and **Json.ReadAsync** read exactly one complete document from a string or stream and throw **FormatException** otherwise.
This covers input which ends early (`{"a":1`, `"abc`), a wrong closing bracket (`[1}`), a wrong or missing separator (`[1 2]`) and content after the value (`{}x`).

Objects and arrays may be nested at most 64 levels deep; reading a deeper document throws **FormatException**.

A stream is read to its end. On a stream which stays open (pipe, socket) the call waits until the writer closes it.

When a value cannot be read into its target type, the exception message names that type and the path (`Unable to convert String to System.Int32 at '/Items[0]/Count'`), with keys of dictionaries and untyped objects shown as `*` or `{key}`. Messages about syntax errors name no type.
Neither contains input, apart from a single JSON punctuation character which was not expected; exceptions thrown by a property setter, a constructor, your own dictionary, an error handler or the source while it is read are passed on unchanged.

To read several values from one source, or to read the first value and ignore the rest, use one **JsonReader** with one **DataReader** and call it repeatedly. It returns null at the end of the source.

```
JsonReader reader = new();
DataReader source = new(textreader);
object value;
while ((value = reader.Read(typeof(object), source)) != null) {
    ...
}
```

Still accepted are trailing commas (`[1,]`), blank input (read as null or the default of a value type), whitespace and NUL padding after the document,
`NaN`, leading zeros, a trailing decimal point inside an array or object (`[1.]`), unknown escapes and duplicate members (the last one wins).

### Options
The behavior when writing json can be modified by specifying **JsonOptions** as last parameter to any call to **Write**.

|Property||
|-|-|
|ExcludeNullProperties|specify true to suppress writing of any null values|
|NamingStrategy|Delegate called when writing property names. Standard strategies are available under using the **NamingStrategies** class|

### Writing properties without a public setter
A property is written iff it is readable, not marked **IgnoreDataMember**, not an indexer, and (it has a public setter or it carries **JsonWrite**).
Mark a get-only, computed, or non-publicly-settable property with `[JsonWrite]` to have it written despite having no public setter.
Properties with a public setter (including `init`) need nothing - they are written as before.

```
[JsonWrite]
public long Id => ComputeId();
```

### Custom Value Types
If values are to be converted to different types than well known framework types a custom converter can be specified with

```
Json.SetCustomConverter(<sourcetype>,<targettype>,<delegate>)
```

The specified delegate is valled when a value of **sourcetype** is read and is to be converted to a property of type **targettype**

### Type names
A string read as **System.Type** is only used to find a type, never to build one, and an assembly which is not loaded is not loaded just because the text names it.
A loaded assembly which forwards the named type to another assembly (`System.Net.Mail.MailMessage, netstandard`) does load that other assembly.
Accepted are plain names (`System.Int32`, `My.Namespace.Outer+Inner`), found in the core library or in Pooshit.Json, and names with the simple name of an assembly which is already loaded (`My.Type, My.Assembly`; version, culture and key token are ignored).
A name without a matching type reads as null. Array, generic, pointer, by-ref and escaped type names and names of assemblies which are not loaded throw **FormatException**.
If the text comes from a trusted source, the former behaviour is restored with

```
Json.SetCustomConverter(typeof(string), typeof(Type), name => Type.GetType((string)name));
```

## FAQ

### Why another Json Lib?

This library was written for a specific project where other libraries were either to overloaded with unnecessary stuff
or just too slow in actual usage.

### So this is the fastest existing library out there?

I don't think so.
While it generally should perform well enough and was tested in some projects it is not optimized in any way at all.
If you need the fastest library of them all you probably should look somewhere else.

Btw. Async methods are proven to be terribly slow as they are only implemented currently to work in async cases. Some refactoring
will be done here later on when everything else seems to work well enough.

### But then it definitively is the smallest library out there?

Probably not ... It was written to just contain the stuff needed to get the job done but again no specific steps were taken
to minimize size.

### Then why bother

Honestly ... if you don't know by now you probably shouldn't. This library is supposed to stay like it is and while obvious bugs or flaws will get fixed
it will not receive any major feature upgrades since it kind of defies the purpose of this library. So don't expect this libary to receive
serialization of expression trees, native code generation or whatever ...