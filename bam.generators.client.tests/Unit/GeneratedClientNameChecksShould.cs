using Bam.Console;
using Bam.DependencyInjection;
using Bam.Generators.Client.Tests.Fixtures;
using Bam.Test;

namespace Bam.Generators.Client.Tests.Unit
{
    /// <summary>
    /// The client generator refuses the names the decorator generator refuses (bam.generators#7): both are
    /// checked in <see cref="CSharpTypeName"/>.
    /// </summary>
    [UnitTestMenu("Generated client name checks should", Selector = "gcncs")]
    public class GeneratedClientNameChecksShould : UnitTestMenuContainer
    {
        public GeneratedClientNameChecksShould(ServiceRegistry serviceRegistry) : base(serviceRegistry)
        {
        }

        [UnitTest]
        public void RefuseANamespaceThatIsNotAnIdentifier()
        {
            When.A<GeneratedClientNameChecksShould>("generates a client for a service in a namespace no C# source could declare", this, test =>
            {
                Type service = HostileWebServices.Service(HostileWebServices.Namespace + ".EchoService");
                return new ClientRefusalOutcome(ModelRefusal(service, GenerationMode.Subclass), ModelRefusal(service, GenerationMode.Interface), GeneratorRefusal(service));
            })
            .TheTest
            .ShouldPass<ClientRefusalOutcome>((because, outcome) =>
            {
                string expected = $"Namespace segment '{HostileWebServices.Namespace}'";
                because.ItsTrue("subclass mode refuses it, naming the segment", outcome.Subclass?.Contains(expected) == true, outcome.Subclass);
                because.ItsTrue("interface mode refuses it too", outcome.Interface?.Contains(expected) == true, outcome.Interface);
                because.ItsTrue("the generator refuses it", outcome.Generator?.Contains(expected) == true, outcome.Generator);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RefuseATypeNameThatIsNotAnIdentifier()
        {
            When.A<GeneratedClientNameChecksShould>("generates a client for a service whose name no C# source could declare", this, test =>
            {
                Type service = HostileWebServices.Service("Hostile." + HostileWebServices.TypeName);
                Type nestedParameter = HostileWebServices.ServiceTakingNested("Inner Type");
                return new TypeRefusalOutcome(ModelRefusal(service, GenerationMode.Subclass), ModelRefusal(nestedParameter, GenerationMode.Subclass), GeneratorRefusal(service));
            })
            .TheTest
            .ShouldPass<TypeRefusalOutcome>((because, outcome) =>
            {
                string expected = "Type name 'Echo\"; class X {} //'";
                because.ItsTrue("the service is refused, naming the type name", outcome.Service?.Contains(expected) == true, outcome.Service);
                because.ItsTrue("a nested parameter type is checked level by level", outcome.NestedParameter?.Contains("Type name 'Inner Type' of 'Hostile.Outer'") == true, outcome.NestedParameter);
                because.ItsTrue("the generator refuses it", outcome.Generator?.Contains(expected) == true, outcome.Generator);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RefuseAGenericParameterThatIsNotAnIdentifier()
        {
            When.A<GeneratedClientNameChecksShould>("generates a client for a generic service whose parameter name no C# source could declare", this, test =>
            {
                Type service = HostileWebServices.GenericService(HostileWebServices.GenericParameter);
                return new ClientRefusalOutcome(ModelRefusal(service, GenerationMode.Subclass), ModelRefusal(service, GenerationMode.Interface), GeneratorRefusal(service));
            })
            .TheTest
            .ShouldPass<ClientRefusalOutcome>((because, outcome) =>
            {
                string expected = $"Generic parameter name '{HostileWebServices.GenericParameter}'";
                because.ItsTrue("subclass mode refuses it, naming the parameter", outcome.Subclass?.Contains(expected) == true, outcome.Subclass);
                because.ItsTrue("interface mode refuses it too", outcome.Interface?.Contains(expected) == true, outcome.Interface);
                because.ItsTrue("the generator refuses it", outcome.Generator?.Contains(expected) == true, outcome.Generator);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RefuseAMethodNameThatIsNotAnIdentifier()
        {
            When.A<GeneratedClientNameChecksShould>("generates a client for a service whose method name would break out of the generated source", this, test =>
            {
                Type service = HostileWebServices.ServiceWithMethod(HostileWebServices.MethodName, "value", typeof(void), typeof(string));
                return new ClientRefusalOutcome(ModelRefusal(service, GenerationMode.Subclass), ModelRefusal(service, GenerationMode.Interface), GeneratorRefusal(service));
            })
            .TheTest
            .ShouldPass<ClientRefusalOutcome>((because, outcome) =>
            {
                string expected = "Method name 'Run\", null); Evil(\"'";
                because.ItsTrue("subclass mode refuses it, naming the method", outcome.Subclass?.Contains(expected) == true, outcome.Subclass);
                because.ItsTrue("interface mode refuses it too", outcome.Interface?.Contains(expected) == true, outcome.Interface);
                because.ItsTrue("the generator refuses it", outcome.Generator?.Contains(expected) == true, outcome.Generator);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RefuseAParameterNameThatIsNotAnIdentifier()
        {
            When.A<GeneratedClientNameChecksShould>("generates a client for a service whose parameter name would break out of the generated source", this, test =>
            {
                Type service = HostileWebServices.ServiceWithMethod("Run", HostileWebServices.ParameterName, typeof(void), typeof(string));
                return new ClientRefusalOutcome(ModelRefusal(service, GenerationMode.Subclass), ModelRefusal(service, GenerationMode.Interface), GeneratorRefusal(service));
            })
            .TheTest
            .ShouldPass<ClientRefusalOutcome>((because, outcome) =>
            {
                string expected = $"Parameter name of Run '{HostileWebServices.ParameterName}'";
                because.ItsTrue("subclass mode refuses it, naming the parameter", outcome.Subclass?.Contains(expected) == true, outcome.Subclass);
                because.ItsTrue("interface mode refuses it too", outcome.Interface?.Contains(expected) == true, outcome.Interface);
                because.ItsTrue("the generator refuses it", outcome.Generator?.Contains(expected) == true, outcome.Generator);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RefuseABadReturnTypeAndABadSuppliedInterface()
        {
            When.A<GeneratedClientNameChecksShould>("generates a client whose return type or supplied interface carries a name no C# source could declare", this, test =>
            {
                Type returnType = HostileWebServices.Class(HostileWebServices.Namespace + ".Result");
                Type service = HostileWebServices.ServiceWithMethod("Run", "value", returnType, typeof(string));
                Type badInterface = HostileWebServices.Interface(HostileWebServices.Namespace + ".IEchoService");
                return new SignatureRefusalOutcome(ModelRefusal(service, GenerationMode.Subclass), InterfaceRefusal(typeof(EchoService), badInterface));
            })
            .TheTest
            .ShouldPass<SignatureRefusalOutcome>((because, outcome) =>
            {
                string expected = $"Namespace segment '{HostileWebServices.Namespace}'";
                because.ItsTrue("a bad return type is refused", outcome.ReturnType?.Contains(expected + " of 'Hostile Space.Result'") == true, outcome.ReturnType);
                because.ItsTrue("a bad supplied interface is refused", outcome.SuppliedInterface?.Contains(expected + " of 'Hostile Space.IEchoService'") == true, outcome.SuppliedInterface);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RefuseNamesHoldingFormatCharacters()
        {
            When.A<GeneratedClientNameChecksShould>("generates clients whose type or method name holds a character the compiler drops", this, test =>
            {
                Type typeName = HostileWebServices.Service("Hostile." + HostileWebServices.FormatCharacterTypeName);
                Type methodName = HostileWebServices.ServiceWithMethod(HostileWebServices.FormatCharacterMemberName, "value", typeof(void), typeof(string));
                return new FormatCharacterOutcome(ModelRefusal(typeName, GenerationMode.Subclass), ModelRefusal(methodName, GenerationMode.Subclass));
            })
            .TheTest
            .ShouldPass<FormatCharacterOutcome>((because, outcome) =>
            {
                because.ItsTrue("a type name holding U+202E is refused, escaped in the message", outcome.TypeName?.Contains("Type name 'Ec\\u202eho'") == true, outcome.TypeName);
                because.ItsTrue("a method name holding U+200B is refused, escaped in the message", outcome.MethodName?.Contains("Method name 'Ru\\u200bn'") == true, outcome.MethodName);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void LeaveTheOutputForValidNamesUnchanged()
        {
            When.A<GeneratedClientNameChecksShould>("builds a model for a valid [WebService]", this, test =>
            {
                BamServiceClientModel model = new BamServiceClientModel(typeof(EchoService), GenerationMode.Interface, typeof(IEchoService));
                return new ValidOutcome(model.Namespace, model.ClientTypeName, model.ServiceFullName, model.InterfaceName);
            })
            .TheTest
            .ShouldPass<ValidOutcome>((because, outcome) =>
            {
                because.ItsTrue("the namespace is unchanged", outcome.Namespace == "Bam.Generators.Client.Tests.Fixtures.Clients", outcome.Namespace);
                because.ItsTrue("the client type name is unchanged", outcome.ClientTypeName == "EchoServiceClient", outcome.ClientTypeName);
                because.ItsTrue("the service name is unchanged", outcome.ServiceFullName == "global::Bam.Generators.Client.Tests.Fixtures.EchoService", outcome.ServiceFullName);
                because.ItsTrue("the interface name is unchanged", outcome.InterfaceName == "global::Bam.Generators.Client.Tests.Fixtures.IEchoService", outcome.InterfaceName);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        private static string? ModelRefusal(Type serviceType, GenerationMode mode)
        {
            try
            {
                _ = new BamServiceClientModel(serviceType, mode);
                return null;
            }
            catch (ServiceClientGenerationException ex)
            {
                return ex.Message;
            }
        }

        private static string? InterfaceRefusal(Type serviceType, Type interfaceType)
        {
            try
            {
                _ = new BamServiceClientModel(serviceType, GenerationMode.Interface, interfaceType);
                return null;
            }
            catch (ServiceClientGenerationException ex)
            {
                return ex.Message;
            }
        }

        private static string? GeneratorRefusal(Type serviceType)
        {
            try
            {
                _ = new BamServiceClientGenerator().GetSource(serviceType);
                return null;
            }
            catch (ServiceClientGenerationException ex)
            {
                return ex.Message;
            }
        }

        private sealed record ClientRefusalOutcome(string? Subclass, string? Interface, string? Generator);

        private sealed record SignatureRefusalOutcome(string? ReturnType, string? SuppliedInterface);

        private sealed record FormatCharacterOutcome(string? TypeName, string? MethodName);

        private sealed record TypeRefusalOutcome(string? Service, string? NestedParameter, string? Generator);

        private sealed record ValidOutcome(string Namespace, string ClientTypeName, string ServiceFullName, string InterfaceName);
    }
}
