using System;

namespace Pooshit.Json.Helpers;

/// <summary>
/// conversion failure whose message is a fixed hint of this library and holds no input
/// </summary>
class LibraryHintException : FormatException {

    /// <summary>
    /// creates a new <see cref="LibraryHintException"/>
    /// </summary>
    /// <param name="hint">fixed text which is safe to show</param>
    public LibraryHintException(string hint)
    : base(hint) {
    }
}
