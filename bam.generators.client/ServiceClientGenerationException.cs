namespace Bam.Generators;

/// <summary>
/// Thrown when a service client cannot be generated for a type — e.g. the type is not a <c>[WebService]</c>,
/// or Subclass mode was requested for a type with non-virtual remotable methods.
/// </summary>
public class ServiceClientGenerationException : Exception
{
    // The service's name prefixes every message. Cut short past this length so a refusal never echoes huge
    // input; long enough for any generic type C# would write.
    private const int MessageTypeNameLength = 1024;

    /// <summary>Initializes a new instance for the specified service type and reason.</summary>
    public ServiceClientGenerationException(Type serviceType, string message)
        : base($"[{CSharpTypeName.Bounded(serviceType.FullName, MessageTypeNameLength)}] {message}")
    {
        ServiceType = serviceType;
    }

    /// <summary>Initializes a new instance for the specified service type, reason and cause.</summary>
    public ServiceClientGenerationException(Type serviceType, string message, Exception innerException)
        : base($"[{CSharpTypeName.Bounded(serviceType.FullName, MessageTypeNameLength)}] {message}", innerException)
    {
        ServiceType = serviceType;
    }

    /// <summary>Gets the service type that could not be generated.</summary>
    public Type ServiceType { get; }
}
