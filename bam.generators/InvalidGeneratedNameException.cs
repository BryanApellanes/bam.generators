namespace Bam.Generators;

/// <summary>
/// Thrown when a name read from metadata is not a valid C# identifier and so cannot be written into generated
/// source: a namespace segment, a type name, a generic parameter name, or a member or parameter name. Source
/// compiled from C# always passes; only names that hand-written or obfuscated IL can carry are refused.
/// Generators wrap this in their own refusal (<c>DecoratorGenerationException</c>,
/// <see cref="ServiceClientGenerationException"/>).
/// </summary>
public class InvalidGeneratedNameException : Exception
{
    /// <summary>Initializes a new instance for the offending name.</summary>
    /// <param name="role">What the name is, e.g. <c>Namespace segment</c> or <c>Type name</c>.</param>
    /// <param name="name">The offending name, or null when there is none.</param>
    /// <param name="type">The type the name belongs to, if any; named in the message.</param>
    public InvalidGeneratedNameException(string role, string? name, Type? type = null)
        : base(MessageFor(role, name, type))
    {
        Role = role;
        Name = name;
    }

    /// <summary>Gets what the name is, e.g. <c>Namespace segment</c> or <c>Type name</c>.</summary>
    public string Role { get; }

    /// <summary>Gets the offending name as read from metadata, or null when there was none.</summary>
    public string? Name { get; }

    private static string MessageFor(string role, string? name, Type? type)
    {
        string of = type == null ? string.Empty : $" of {CSharpTypeName.ForMessage(type.FullName ?? type.Name)}";
        return $"{role} {CSharpTypeName.ForMessage(name)}{of} is not a valid C# identifier.";
    }
}
