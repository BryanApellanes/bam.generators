using System.Reflection;
using Bam.Server;

namespace Bam.Generators;

/// <summary>
/// Handlebars render model for a generated service client. Reflects a <c>[WebService]</c> type into the
/// data the client templates consume, validating the type per the chosen <see cref="GenerationMode"/>.
/// </summary>
public class BamServiceClientModel
{
    /// <summary>Builds the model for <paramref name="serviceType"/>, validating it for <paramref name="mode"/>.</summary>
    /// <exception cref="ServiceClientGenerationException">
    /// Thrown when the type is not a <c>[WebService]</c>, when a name the client would be written with is not a
    /// valid C# identifier (a namespace segment, type name, generic parameter name, method name or parameter
    /// name: only IL can carry such a name), when a remotable method's name is overloaded (the
    /// <c>/invoke</c> host finds a method by name alone, so it refuses an overloaded one), or when Subclass mode
    /// is requested but some remotable method is not virtual.
    /// </exception>
    public BamServiceClientModel(Type serviceType, GenerationMode mode = GenerationMode.Subclass, Type? interfaceType = null)
    {
        if (!Attribute.IsDefined(serviceType, typeof(WebServiceAttribute)))
        {
            throw new ServiceClientGenerationException(serviceType, "Type is not adorned with [WebService].");
        }

        ServiceType = serviceType;
        Mode = mode;
        InterfaceType = interfaceType;

        MethodInfo[] methods = serviceType
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && !m.IsGenericMethodDefinition && m.DeclaringType != typeof(object))
            .ToArray();

        // Checked before anything else reads the names, so no later message echoes one.
        RequireWrittenNames(serviceType, interfaceType, methods);

        string[] overloaded = OverloadedNames(serviceType, methods);
        if (overloaded.Length > 0)
        {
            throw new ServiceClientGenerationException(serviceType,
                $"Overloaded methods can't be called through /invoke, which finds a method by name alone: {string.Join(", ", overloaded)}. " +
                "Give each overload its own name.");
        }

        if (mode == GenerationMode.Subclass)
        {
            string[] nonVirtual = methods
                .Where(m => !(m.IsVirtual && !m.IsFinal))
                .Select(m => m.Name)
                .ToArray();
            if (nonVirtual.Length > 0)
            {
                throw new ServiceClientGenerationException(serviceType,
                    $"Subclass mode requires virtual remotable methods. Non-virtual: {string.Join(", ", nonVirtual)}. " +
                    "Make them virtual or use GenerationMode.Interface.");
            }
        }

        Methods = methods.Select(m => new BamServiceClientMethodModel(serviceType, m, mode)).ToList();
    }

    /// <summary>The service type being wrapped.</summary>
    public Type ServiceType { get; }
    /// <summary>The generation mode.</summary>
    public GenerationMode Mode { get; }
    /// <summary>The interface to implement in Interface mode, if explicitly supplied.</summary>
    public Type? InterfaceType { get; }
    /// <summary>The remotable methods reflected from the service type.</summary>
    public List<BamServiceClientMethodModel> Methods { get; }

    /// <summary>The namespace of the generated client.</summary>
    public string Namespace => (ServiceType.Namespace ?? "Bam.Generated") + ".Clients";
    /// <summary>The fully-qualified name of the service type (used in <c>typeof(...)</c>).</summary>
    public string ServiceFullName => CSharpTypeName.Of(ServiceType);
    /// <summary>The generated client's simple type name.</summary>
    public string ClientTypeName => ServiceType.Name + "Client";
    /// <summary>The fully-qualified base type for Subclass mode.</summary>
    public string BaseTypeName => CSharpTypeName.Of(ServiceType);
    /// <summary>The fully-qualified interface for Interface mode (supplied, or the <c>I{Name}</c> convention).</summary>
    public string InterfaceName => InterfaceType != null
        ? CSharpTypeName.Of(InterfaceType)
        : $"global::{(ServiceType.Namespace == null ? string.Empty : ServiceType.Namespace + ".")}I{ServiceType.Name}";

    /// <summary>
    /// The remotable method names the <c>/invoke</c> host can't resolve, each with its overload count. Ambiguity is
    /// decided the way the host decides it, with <see cref="Type.GetMethod(string, BindingFlags)"/> over public
    /// instance and static methods (inherited ones included): same-name methods with differing signatures are
    /// ambiguous, including a static, generic or base-type one the client wouldn't generate. A <c>new</c> method
    /// hiding a base method with the same signature resolves to the most derived one, so it isn't refused.
    /// </summary>
    private static string[] OverloadedNames(Type serviceType, IEnumerable<MethodInfo> methods)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        List<string> overloaded = new List<string>();
        foreach (string name in methods.Select(m => m.Name).Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal))
        {
            try
            {
                _ = serviceType.GetMethod(name, flags);
            }
            catch (AmbiguousMatchException)
            {
                int signatures = serviceType.GetMethods(flags)
                    .Where(m => string.Equals(m.Name, name, StringComparison.Ordinal))
                    .Select(SignatureOf)
                    .Distinct(StringComparer.Ordinal)
                    .Count();
                overloaded.Add($"{name} ({signatures} overloads)");
            }
        }

        return overloaded.ToArray();
    }

    // Every name the client writes comes from metadata. CSharpTypeName checks each namespace segment, type
    // name and generic parameter name as it writes it; checking them all here, before anything is rendered,
    // refuses the type with the same exception as every other refusal.
    private void RequireWrittenNames(Type serviceType, Type? interfaceType, MethodInfo[] methods)
    {
        try
        {
            CSharpTypeName.Of(serviceType);
            CSharpTypeName.RequireNamespace(Namespace);
            CSharpTypeName.RequireIdentifier(ClientTypeName, "Client type name");
            if (interfaceType != null)
            {
                CSharpTypeName.Of(interfaceType);
            }

            foreach (MethodInfo method in methods)
            {
                CSharpTypeName.RequireIdentifier(method.Name, "Method name");
                CSharpTypeName.Of(method.ReturnType);
                foreach (ParameterInfo parameter in method.GetParameters())
                {
                    CSharpTypeName.RequireIdentifier(parameter.Name, $"Parameter name of {method.Name}");
                    CSharpTypeName.Of(parameter.ParameterType);
                }
            }
        }
        catch (InvalidGeneratedNameException ex)
        {
            throw new ServiceClientGenerationException(serviceType, ex.Message, ex);
        }
    }

    private static string SignatureOf(MethodInfo method)
    {
        string parameters = string.Join(",", method.GetParameters().Select(p => p.ParameterType.ToString()));
        return $"{(method.IsGenericMethodDefinition ? method.GetGenericArguments().Length : 0)}({parameters})";
    }
}
