using Bam.DependencyInjection;
using Bam.Logging;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Bam.Generators.Decorators
{
    /// <summary>
    /// Handlebars render model for a generated decorator. Reflects a service interface and its implementation
    /// into the data the decorator templates consume, validating that the pair can be decorated.
    /// </summary>
    public class DecoratorModel
    {
        /// <summary>
        /// Builds the model for decorating <paramref name="implementationType"/> as
        /// <paramref name="interfaceType"/>.
        /// </summary>
        /// <param name="interfaceType">The service interface the decorator implements.</param>
        /// <param name="implementationType">
        /// The implementation type the decorator wraps, or null to decorate the interface alone: the decorator
        /// is then typed on the interface (<c>Decorator&lt;I, I&gt;</c>) and wraps any instance of it, for
        /// services whose implementation is internal or chosen at resolve time.
        /// </param>
        /// <exception cref="DecoratorGenerationException">
        /// Thrown when <paramref name="interfaceType"/> is not a closed, public interface;
        /// <paramref name="implementationType"/> is not a closed, public class that implements it; or the
        /// interface declares a member generated code cannot implement (static, init-only, ref-returning or
        /// pointer-typed).
        /// </exception>
        public DecoratorModel(Type interfaceType, Type? implementationType)
            : this(interfaceType, implementationType, true)
        {
        }

        /// <summary>
        /// Builds the model for decorating <paramref name="implementationType"/> as
        /// <paramref name="interfaceType"/>, choosing whether the <c>ServiceRegistry</c> extension methods are
        /// generated.
        /// </summary>
        /// <param name="interfaceType">The service interface the decorator implements.</param>
        /// <param name="implementationType">The implementation type the decorator wraps, or null to decorate the interface alone.</param>
        /// <param name="registryExtensions">
        /// True to generate the <c>Decorate</c> method and the <c>this ServiceRegistry</c> hook overloads, which
        /// reference <c>bam.base</c>; false to generate only the decorator and the hook overloads on the service
        /// instance, so the output compiles against the decorator runtime alone.
        /// </param>
        /// <exception cref="DecoratorGenerationException">The pair cannot be decorated; see <see cref="DecoratorModel(Type, Type)"/>.</exception>
        public DecoratorModel(Type interfaceType, Type? implementationType, bool registryExtensions)
        {
            ArgumentNullException.ThrowIfNull(interfaceType);
            implementationType ??= interfaceType;
            Validate(interfaceType, implementationType);

            InterfaceType = interfaceType;
            ImplementationType = implementationType;
            RegistryExtensions = registryExtensions;
            if (!CSharpTypeName.IsIdentifier(DecoratorTypeName))
            {
                throw new DecoratorGenerationException(interfaceType, $"{CSharpTypeName.ForMessage(DecoratorTypeName)} is not a valid C# type name; {CSharpTypeName.ForMessage(implementationType.FullName)} cannot be decorated.");
            }

            Methods = new List<DecoratorMethodModel>();
            Properties = new List<DecoratorPropertyModel>();
            Events = new List<DecoratorEventModel>();

            // Every name the decorator writes comes from metadata. CSharpTypeName checks each namespace
            // segment, type name and generic parameter name as it writes it; checking them all here, before
            // anything is rendered, turns a refusal into the same exception as every other.
            try
            {
                CSharpTypeName.RequireNamespace(Namespace);
                _interfaceName = CSharpTypeName.Of(InterfaceType);
                _implementationName = CSharpTypeName.Of(ImplementationType);
                InterfaceSimpleName = CSharpTypeName.SimpleNameOf(InterfaceType);
                ImplementationSimpleName = CSharpTypeName.SimpleNameOf(ImplementationType);

                ReflectMembers();
                RequireMemberTypeNames();
                Hooks = BuildHooks();
            }
            catch (InvalidGeneratedNameException ex)
            {
                throw new DecoratorGenerationException(interfaceType, ex.Message, ex);
            }
        }

        private readonly string _interfaceName;
        private readonly string _implementationName;

        /// <summary>Gets the service interface the decorator implements.</summary>
        public Type InterfaceType { get; }

        /// <summary>
        /// Gets the implementation type the decorator wraps. When the interface alone is decorated this is the
        /// interface itself; see <see cref="InterfaceOnly"/>.
        /// </summary>
        public Type ImplementationType { get; }

        /// <summary>
        /// Gets a value indicating whether the decorator is typed on the interface alone
        /// (<c>Decorator&lt;I, I&gt;</c>, constructor taking an <c>I</c>) rather than on an implementation type.
        /// Such a decorator wraps any instance of the interface, and handlers are told the method on that
        /// instance's runtime type, mapped through its interface map. Unlike an implementation-typed decorator,
        /// which refuses any instance that is not its <c>T</c>, the instance here can be a wrapper or another
        /// implementation, and the attributes of the real service's methods are not on its methods. A handler
        /// that guards a call must therefore key on the method name or on attributes of the interface, never on
        /// attributes or the declaring type of one implementation.
        /// </summary>
        public bool InterfaceOnly => ImplementationType == InterfaceType;

        /// <summary>
        /// Gets a value indicating whether the <c>ServiceRegistry</c> extension methods are generated: the
        /// <c>Decorate</c> method and the <c>this ServiceRegistry</c> hook overloads. When false, the generated
        /// source references the decorator runtime alone.
        /// </summary>
        public bool RegistryExtensions { get; }

        /// <summary>Gets the methods of the interface and the interfaces it inherits.</summary>
        public List<DecoratorMethodModel> Methods { get; }

        /// <summary>Gets the properties and indexers of the interface and the interfaces it inherits.</summary>
        public List<DecoratorPropertyModel> Properties { get; }

        /// <summary>Gets the events of the interface and the interfaces it inherits.</summary>
        public List<DecoratorEventModel> Events { get; }

        /// <summary>Gets the typed extension-method hooks: one per intercepted method name and phase.</summary>
        public List<DecoratorHookModel> Hooks { get; }

        /// <summary>Gets the namespace of the generated decorator.</summary>
        public string Namespace => GeneratedDecorators.NamespaceOf(ImplementationType);

        /// <summary>Gets the generated decorator's simple type name, e.g. <c>EchoServiceDecorator</c>.</summary>
        public string DecoratorTypeName => GeneratedDecorators.TypeNameOf(ImplementationType);

        /// <summary>Gets the simple name of the generated static class holding the extension methods.</summary>
        public string ExtensionsTypeName => DecoratorTypeName + "Extensions";

        /// <summary>Gets the name of the generated extension method that decorates the service in a registry, e.g. <c>DecorateEchoService</c>.</summary>
        public string DecorateMethodName => "Decorate" + GeneratedDecorators.SimpleName(ImplementationType);

        /// <summary>Gets the full name of the generated decorator type, as used to find it in a compiled assembly.</summary>
        public string DecoratorFullName => Namespace + "." + DecoratorTypeName;

        /// <summary>Gets the name of the file the decorator is written to.</summary>
        public string FileName => DecoratorTypeName + ".cs";

        /// <summary>Gets the fully-qualified name of the service interface.</summary>
        public string InterfaceName => _interfaceName;

        /// <summary>Gets the fully-qualified name of the implementation type.</summary>
        public string ImplementationName => _implementationName;

        /// <summary>
        /// Gets the interface's simple name as metadata holds it (<c>IEchoService</c>, <c>IBoxService`1</c>),
        /// as the generated doc comments write it. Checked like every other name written into the source.
        /// </summary>
        public string InterfaceSimpleName { get; }

        /// <summary>
        /// Gets the implementation type's simple name as metadata holds it, as the generated doc comments
        /// write it. Checked like every other name written into the source.
        /// </summary>
        public string ImplementationSimpleName { get; }

        /// <summary>Gets the fully-qualified base type of the generated decorator.</summary>
        public string BaseTypeName => $"global::Bam.Generators.Decorators.Decorator<{InterfaceName}, {ImplementationName}>";

        /// <summary>Gets the fully-qualified type of the registration the generated decorate method returns.</summary>
        public string RegistrationTypeName => $"global::Bam.Generators.Decorators.DecoratorRegistration<{InterfaceName}, {ImplementationName}>";

        /// <summary>Gets the methods handlers run for, each of which gets a field holding its <c>MethodInfo</c>.</summary>
        public List<DecoratorMethodModel> InterceptedMethods => Methods.Where(method => method.IsIntercepted).ToList();

        /// <summary>Gets the fully-qualified type of the context handed to typed handlers.</summary>
        public string ContextTypeName => $"global::Bam.Generators.Decorators.DecoratorInvocationContext<{ImplementationName}>";

        /// <summary>
        /// Gets one type from each assembly the generated source depends on, for referencing those assemblies
        /// when the source is compiled. That is more than the types the source names: the compiler also needs
        /// the assembly of every base class and interface of the types it touches, wherever they live.
        /// </summary>
        public Type[] ReferencedTypes
        {
            get
            {
                List<Type> types = new List<Type>
                {
                    InterfaceType,
                    ImplementationType,
                    typeof(Decorator<>),
                    typeof(IDecoratorLogger)
                };
                if (RegistryExtensions)
                {
                    types.Add(typeof(ServiceRegistry));
                    types.Add(typeof(ILogger));
                }

                types.AddRange(Members.SelectMany(member => member.ReferencedTypes));

                return types
                    .SelectMany(Flatten)
                    .Where(type => !type.IsGenericParameter)
                    .SelectMany(WithAncestors)
                    .SelectMany(Flatten)
                    .Where(type => !type.IsGenericParameter)
                    .GroupBy(type => type.Assembly)
                    .Select(group => group.First())
                    .ToArray();
            }
        }

        private IEnumerable<DecoratorMemberModel> Members => Properties.Cast<DecoratorMemberModel>().Concat(Events).Concat(Methods);

        private static void Validate(Type interfaceType, Type implementationType)
        {
            if (!interfaceType.IsInterface)
            {
                throw new DecoratorGenerationException(interfaceType, "Type is not an interface. A decorator stands in for a service interface.");
            }

            if (interfaceType.ContainsGenericParameters)
            {
                throw new DecoratorGenerationException(interfaceType, "Interface is an open generic type. Decorate a closed type such as IRepository<Person>.");
            }

            // The interface itself stands in for the implementation when the interface alone is decorated.
            if (implementationType != interfaceType)
            {
                if (!implementationType.IsClass || implementationType.ContainsGenericParameters)
                {
                    throw new DecoratorGenerationException(interfaceType, $"{implementationType.FullName} is not a closed class type.");
                }

                if (!interfaceType.IsAssignableFrom(implementationType))
                {
                    throw new DecoratorGenerationException(interfaceType, $"{implementationType.FullName} does not implement the interface.");
                }
            }

            if (!interfaceType.IsVisible || !implementationType.IsVisible)
            {
                throw new DecoratorGenerationException(interfaceType, $"The interface and {implementationType.FullName} must both be public to be referenced from generated code.");
            }
        }

        private void ReflectMembers()
        {
            // Names a public member of the generated class may not take: the class's own name, and everything
            // it inherits from the decorator base. Interface members with these names are implemented explicitly.
            HashSet<string> reserved = new HashSet<string>(
                typeof(Decorator<,>)
                    .GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                    .Select(member => member.Name))
            {
                DecoratorTypeName
            };
            HashSet<string> emitted = new HashSet<string>();
            Dictionary<string, MemberTypes> kinds = new Dictionary<string, MemberTypes>();

            List<Type> interfaces = new List<Type> { InterfaceType };
            interfaces.AddRange(InterfaceType.GetInterfaces());
            foreach (Type declaring in interfaces)
            {
                foreach (PropertyInfo property in declaring.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    RequireSupported(property);
                    RequireIdentifiers(property.Name, property.GetIndexParameters());
                    string signature = property.GetIndexParameters().Length == 0
                        ? property.Name
                        : "this[" + SignatureOf(property.GetIndexParameters()) + "]";
                    Properties.Add(new DecoratorPropertyModel(declaring, property, IsExplicit(reserved, emitted, kinds, property, signature)));
                }

                foreach (EventInfo eventInfo in declaring.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    RequireIdentifiers(eventInfo.Name, Array.Empty<ParameterInfo>());
                    Events.Add(new DecoratorEventModel(declaring, eventInfo, IsExplicit(reserved, emitted, kinds, eventInfo, eventInfo.Name)));
                }

                foreach (MethodInfo method in declaring.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    if (method.IsSpecialName)
                    {
                        continue; // property and event accessors
                    }

                    RequireSupported(method);
                    RequireIdentifiers(method.Name, method.GetParameters());
                    string signature = $"{method.Name}`{method.GetGenericArguments().Length}({SignatureOf(method.GetParameters())})";
                    bool isExplicit = IsExplicit(reserved, emitted, kinds, method, signature) || method.IsGenericMethodDefinition;
                    Methods.Add(new DecoratorMethodModel(declaring, method, isExplicit, Methods.Count));
                }
            }

            RequireNoStaticMembers(interfaces);
        }

        // A member is explicit when a public member would not compile: its name is reserved, a member with the
        // same signature has already been emitted for another interface, or a member of another kind (a property
        // Count and a method Count, from two interfaces) already took the name.
        private static bool IsExplicit(HashSet<string> reserved, HashSet<string> emitted, Dictionary<string, MemberTypes> kinds, MemberInfo member, string signature)
        {
            bool alreadyEmitted = !emitted.Add(signature);
            bool takenByAnotherKind = kinds.TryGetValue(member.Name, out MemberTypes kind) && kind != member.MemberType;
            kinds.TryAdd(member.Name, member.MemberType);
            return alreadyEmitted || takenByAnotherKind || reserved.Contains(member.Name);
        }

        // Names are written into generated source verbatim. Source compiled from C# always passes; this refuses
        // names only hand-written or obfuscated IL can carry, which would otherwise corrupt the generated file.
        private void RequireIdentifiers(string memberName, ParameterInfo[] parameters)
        {
            if (!CSharpTypeName.IsIdentifier(memberName))
            {
                throw new DecoratorGenerationException(InterfaceType, $"Member name {CSharpTypeName.ForMessage(memberName)} is not a valid C# identifier.");
            }

            foreach (ParameterInfo parameter in parameters)
            {
                if (!CSharpTypeName.IsIdentifier(parameter.Name))
                {
                    throw new DecoratorGenerationException(InterfaceType, $"{CSharpTypeName.ForMessage(memberName)} has a parameter whose name is not a valid C# identifier.");
                }
            }
        }

        // The types every member writes (its declaring interface, return, parameter, property and handler
        // types) and the names of a generic method's parameters, checked before anything is rendered.
        private void RequireMemberTypeNames()
        {
            foreach (DecoratorMemberModel member in Members)
            {
                foreach (Type type in member.ReferencedTypes)
                {
                    CSharpTypeName.Of(type);
                }
            }

            foreach (DecoratorMethodModel method in Methods.Where(method => method.Method.IsGenericMethodDefinition))
            {
                foreach (Type parameter in method.Method.GetGenericArguments())
                {
                    CSharpTypeName.GenericParameterName(parameter);
                }
            }
        }

        private static string SignatureOf(ParameterInfo[] parameters)
        {
            return string.Join(",", parameters.Select(parameter => DecoratedMethod.SignatureOf(parameter.ParameterType)));
        }

        private void RequireSupported(PropertyInfo property)
        {
            MethodInfo? setter = property.SetMethod;
            if (setter != null && setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)))
            {
                throw new DecoratorGenerationException(InterfaceType, $"Property {property.Name} is init-only, which a decorator cannot forward.");
            }

            if (property.PropertyType.IsByRef)
            {
                throw new DecoratorGenerationException(InterfaceType, $"Property {property.Name} returns by reference, which is not supported.");
            }

            if (IsPointer(property.PropertyType))
            {
                throw new DecoratorGenerationException(InterfaceType, $"Property {property.Name} is pointer-typed, which a decorator cannot forward: generated code is not unsafe.");
            }
        }

        private void RequireSupported(MethodInfo method)
        {
            if (method.ReturnType.IsByRef)
            {
                throw new DecoratorGenerationException(InterfaceType, $"Method {method.Name} returns by reference, which is not supported.");
            }

            if (IsPointer(method.ReturnType) || method.GetParameters().Any(parameter => IsPointer(parameter.ParameterType)))
            {
                throw new DecoratorGenerationException(InterfaceType, $"Method {method.Name} uses a pointer type, which a decorator cannot forward: generated code is not unsafe.");
            }
        }

        // A pointer anywhere in the type: int*, int*[], ref int*, delegate*<int, void>, List<int*[]>.
        private static bool IsPointer(Type type)
        {
            Type candidate = type;
            while (candidate.HasElementType)
            {
                if (candidate.IsPointer || candidate.IsFunctionPointer)
                {
                    return true;
                }

                candidate = candidate.GetElementType()!;
            }

            if (candidate.IsPointer || candidate.IsFunctionPointer)
            {
                return true;
            }

            return candidate.IsGenericType && candidate.GetGenericArguments().Any(IsPointer);
        }

        private void RequireNoStaticMembers(List<Type> interfaces)
        {
            foreach (Type declaring in interfaces)
            {
                MethodInfo? member = declaring
                    .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .FirstOrDefault(method => method.IsAbstract);
                if (member != null)
                {
                    throw new DecoratorGenerationException(InterfaceType, $"{declaring.Name}.{member.Name} is a static abstract member, which a decorator cannot implement.");
                }
            }
        }

        private List<DecoratorHookModel> BuildHooks()
        {
            List<DecoratorHookModel> hooks = new List<DecoratorHookModel>();
            foreach (IGrouping<string, DecoratorMethodModel> overloads in Methods.Where(method => method.IsIntercepted).GroupBy(method => method.Name))
            {
                string? resultTypeName = HandlerResultTypeName(overloads.ToList());
                foreach (DecoratorPhase phase in new DecoratorPhase[] { DecoratorPhase.Start, DecoratorPhase.End, DecoratorPhase.Error })
                {
                    hooks.Add(new DecoratorHookModel(this, overloads.Key, phase, resultTypeName));
                }
            }

            return hooks;
        }

        // The type a typed handler returns: the method's result in nullable form, so that returning null means
        // "no override". Null when the overloads do not agree on one concrete type.
        private static string? HandlerResultTypeName(List<DecoratorMethodModel> overloads)
        {
            Type? resultType = overloads[0].ResultType;
            if (resultType == null || ContainsGenericParameter(resultType) || overloads.Any(overload => overload.ResultType != resultType))
            {
                return null;
            }

            // A method whose result is itself awaitable (Task<Task<int>>, a custom awaitable) gets no typed
            // Func hook: a handler can never hand an awaitable back as a result, so the hook would be refused
            // the moment anything subscribed to it. The Action hook and the untyped API remain.
            if (Awaitable.Is(resultType))
            {
                return null;
            }

            string name = overloads[0].ResultTypeName!;
            bool alreadyNullable = name.EndsWith('?') || Nullable.GetUnderlyingType(resultType) != null;
            return alreadyNullable ? name : name + "?";
        }

        private static bool ContainsGenericParameter(Type type)
        {
            return Flatten(type).Any(candidate => candidate.IsGenericParameter);
        }

        // The type itself, its base classes and every interface it implements or inherits.
        private static IEnumerable<Type> WithAncestors(Type type)
        {
            yield return type;
            for (Type? baseType = type.BaseType; baseType != null; baseType = baseType.BaseType)
            {
                yield return baseType;
            }

            foreach (Type implemented in type.GetInterfaces())
            {
                yield return implemented;
            }
        }

        // The type itself plus everything it is built from: element types and generic arguments.
        private static IEnumerable<Type> Flatten(Type type)
        {
            if (type.HasElementType)
            {
                return Flatten(type.GetElementType()!);
            }

            if (type.IsGenericType)
            {
                return new Type[] { type }.Concat(type.GetGenericArguments().SelectMany(Flatten));
            }

            return new Type[] { type };
        }
    }
}
