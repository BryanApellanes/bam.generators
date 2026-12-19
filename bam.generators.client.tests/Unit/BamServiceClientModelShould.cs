using Bam.Console;
using Bam.DependencyInjection;
using Bam.Generators.Client.Tests.Fixtures;
using Bam.Test;

namespace Bam.Generators.Client.Tests.Unit
{
    [UnitTestMenu("BamServiceClientModel should", Selector = "bscms")]
    public class BamServiceClientModelShould : UnitTestMenuContainer
    {
        public BamServiceClientModelShould(ServiceRegistry serviceRegistry) : base(serviceRegistry)
        {
        }

        [UnitTest]
        public void BuildForAValidWebServiceInSubclassMode()
        {
            BamServiceClientModel? model = null;
            When.A<object>("building a subclass model for a valid [WebService]",
                () => new object(),
                (o) =>
                {
                    model = new BamServiceClientModel(typeof(EchoService), GenerationMode.Subclass);
                    return o;
                })
            .TheTest
            .ShouldPass(because =>
            {
                because.ItsTrue("the model is built", () => model != null);
                because.ItsTrue("it reflects the three remotable methods", () => model!.Methods.Count == 3);
                because.ItsTrue("the client type name is EchoServiceClient", () => model!.ClientTypeName == "EchoServiceClient");
                because.ItsTrue("the base type is fully qualified", () => model!.BaseTypeName == "global::Bam.Generators.Client.Tests.Fixtures.EchoService");
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RejectATypeWithoutWebServiceAttribute()
        {
            bool threw = false;
            When.A<object>("building a model for a non-[WebService] type",
                () => new object(),
                (o) =>
                {
                    try { _ = new BamServiceClientModel(typeof(NotAWebService), GenerationMode.Subclass); }
                    catch (ServiceClientGenerationException) { threw = true; }
                    return o;
                })
            .TheTest
            .ShouldPass(because => because.ItsTrue("it throws ServiceClientGenerationException", () => threw))
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RejectNonVirtualMethodsInSubclassMode()
        {
            bool threw = false;
            When.A<object>("building a subclass model for a [WebService] with a non-virtual method",
                () => new object(),
                (o) =>
                {
                    try { _ = new BamServiceClientModel(typeof(SealedEchoService), GenerationMode.Subclass); }
                    catch (ServiceClientGenerationException) { threw = true; }
                    return o;
                })
            .TheTest
            .ShouldPass(because => because.ItsTrue("it throws ServiceClientGenerationException", () => threw))
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RejectOverloadedMethodsInEitherMode()
        {
            When.A<Type>("building a model for a [WebService] that overloads a method",
                typeof(OverloadedEchoService),
                (serviceType) => new OverloadOutcome(
                    MessageFor(serviceType, GenerationMode.Subclass),
                    MessageFor(serviceType, GenerationMode.Interface)))
            .TheTest
            .ShouldPass<OverloadOutcome>((because, outcome) =>
            {
                because.ItsTrue("Subclass mode refuses it", outcome.SubclassMessage != null);
                because.ItsTrue("Interface mode refuses it", outcome.InterfaceMessage != null);
                because.ItsTrue("the message names the overloaded method and its count", outcome.SubclassMessage?.Contains("Echo (2 overloads)") ?? false);
                because.ItsTrue("the message leaves out methods that aren't overloaded", !(outcome.SubclassMessage?.Contains("Ping") ?? true));
                because.ItsTrue("the message names the service type", outcome.SubclassMessage?.Contains(typeof(OverloadedEchoService).FullName!) ?? false);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RejectAnOverloadInheritedFromABaseType()
        {
            When.A<Type>("building a model for a [WebService] whose method shares its name with a public base-type method",
                typeof(InheritedOverloadEchoService),
                (serviceType) => MessageFor(serviceType, GenerationMode.Interface) ?? string.Empty)
            .TheTest
            .ShouldPass<string>((because, message) =>
            {
                because.ItsTrue("it is refused, because the host searches inherited methods too", message.Contains("Echo (2 overloads)"));
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RejectStaticAndGenericOverloads()
        {
            When.A<Type>("building models for [WebService]s whose Echo is overloaded by a static and by a generic method",
                typeof(StaticOverloadEchoService),
                (serviceType) => new StaticGenericOutcome(
                    MessageFor(serviceType, GenerationMode.Interface),
                    MessageFor(typeof(GenericOverloadEchoService), GenerationMode.Interface)))
            .TheTest
            .ShouldPass<StaticGenericOutcome>((because, outcome) =>
            {
                because.ItsTrue("a static overload is refused", outcome.StaticMessage?.Contains("Echo (2 overloads)") ?? false);
                because.ItsTrue("a generic overload is refused", outcome.GenericMessage?.Contains("Echo (2 overloads)") ?? false);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void AcceptAMethodThatHidesABaseMethodWithTheSameSignature()
        {
            When.A<Type>("building a subclass model for a [WebService] that hides a base Echo with the same signature",
                typeof(HidingEchoService),
                (serviceType) => MessageFor(serviceType, GenerationMode.Subclass) ?? string.Empty)
            .TheTest
            .ShouldPass<string>((because, message) =>
            {
                because.ItsTrue("it is not refused, because the host resolves the derived method", message.Length == 0);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void AcceptAServiceWithoutOverloads()
        {
            When.A<Type>("building a subclass model for a [WebService] with distinct method names",
                typeof(EchoService),
                (serviceType) => MessageFor(serviceType, GenerationMode.Subclass) ?? string.Empty)
            .TheTest
            .ShouldPass<string>((because, message) =>
            {
                because.ItsTrue("it is not refused", message.Length == 0);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void AllowNonVirtualMethodsInInterfaceMode()
        {
            BamServiceClientModel? model = null;
            When.A<object>("building an interface-mode model for a [WebService] with a non-virtual method",
                () => new object(),
                (o) =>
                {
                    model = new BamServiceClientModel(typeof(SealedEchoService), GenerationMode.Interface);
                    return o;
                })
            .TheTest
            .ShouldPass(because =>
            {
                because.ItsTrue("the model is built without throwing", () => model != null);
                because.ItsTrue("the mode is Interface", () => model!.Mode == GenerationMode.Interface);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        private static string? MessageFor(Type serviceType, GenerationMode mode)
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

        private sealed record OverloadOutcome(string? SubclassMessage, string? InterfaceMessage);

        private sealed record StaticGenericOutcome(string? StaticMessage, string? GenericMessage);
    }
}
