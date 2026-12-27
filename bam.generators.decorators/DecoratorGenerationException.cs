namespace Bam.Generators.Decorators
{
    /// <summary>
    /// Thrown when a decorator cannot be generated for a service — for example the service type is not an
    /// interface, the implementation does not implement it, or a member cannot be expressed in generated code.
    /// </summary>
    public class DecoratorGenerationException : Exception
    {
        // The interface's name prefixes every message. Cut short past this length so a refusal never echoes
        // huge input; long enough for any generic type C# would write.
        private const int MessageTypeNameLength = 1024;

        /// <summary>Initializes a new instance for the specified service interface and reason.</summary>
        /// <param name="interfaceType">The service interface a decorator was requested for.</param>
        /// <param name="message">Why it could not be generated.</param>
        public DecoratorGenerationException(Type interfaceType, string message)
            : base($"[{CSharpTypeName.Bounded(interfaceType.FullName, MessageTypeNameLength)}] {message}")
        {
            InterfaceType = interfaceType;
        }

        /// <summary>Initializes a new instance for the specified service interface, reason and cause.</summary>
        /// <param name="interfaceType">The service interface a decorator was requested for.</param>
        /// <param name="message">Why it could not be generated.</param>
        /// <param name="innerException">The underlying failure.</param>
        public DecoratorGenerationException(Type interfaceType, string message, Exception innerException)
            : base($"[{CSharpTypeName.Bounded(interfaceType.FullName, MessageTypeNameLength)}] {message}", innerException)
        {
            InterfaceType = interfaceType;
        }

        /// <summary>Gets the service interface a decorator could not be generated for.</summary>
        public Type InterfaceType { get; }
    }
}
