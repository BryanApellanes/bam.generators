using System.Reflection;
using System.Reflection.Emit;
using Bam.Server;

namespace Bam.Generators.Client.Tests.Fixtures
{
    /// <summary>
    /// Emits <c>[WebService]</c> types carrying names no C# source could declare: only IL can carry them, so
    /// they are built with <see cref="AssemblyBuilder"/> rather than written. Each call defines its own assembly.
    /// </summary>
    public static class HostileWebServices
    {
        /// <summary>A namespace segment that is not an identifier.</summary>
        public const string Namespace = "Hostile Space";

        /// <summary>A type name that is not an identifier.</summary>
        public const string TypeName = "Echo\"; class X {} //";

        /// <summary>A generic parameter name that is not an identifier.</summary>
        public const string GenericParameter = "T> void Run<T";

        /// <summary>Emits an empty public <c>[WebService]</c> class with the given full name.</summary>
        public static Type Service(string fullName)
        {
            TypeBuilder service = NewService(fullName);
            return service.CreateType();
        }

        /// <summary>Emits a public generic <c>[WebService]</c> class <c>Hostile.Box`1</c> whose generic parameter has the given name.</summary>
        public static Type GenericService(string genericParameter)
        {
            TypeBuilder service = NewService("Hostile.Box`1");
            service.DefineGenericParameters(genericParameter);
            return service.CreateType();
        }

        /// <summary>
        /// Emits a public <c>[WebService]</c> class <c>Hostile.EchoService</c> with one virtual method,
        /// <c>void Run(value)</c>, whose parameter type is a nested class with the given name.
        /// </summary>
        public static Type ServiceTakingNested(string nestedName)
        {
            TypeBuilder outer = NewModule().DefineType("Hostile.Outer", TypeAttributes.Public | TypeAttributes.Class);
            TypeBuilder nested = outer.DefineNestedType(nestedName, TypeAttributes.NestedPublic | TypeAttributes.Class);
            outer.CreateType();
            Type nestedType = nested.CreateType();

            TypeBuilder service = NewService("Hostile.EchoService");
            MethodBuilder run = service.DefineMethod("Run", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot, typeof(void), new Type[] { nestedType });
            run.DefineParameter(1, ParameterAttributes.None, "value");
            run.GetILGenerator().Emit(OpCodes.Ret);
            return service.CreateType();
        }

        private static TypeBuilder NewService(string fullName)
        {
            TypeBuilder service = NewModule().DefineType(fullName, TypeAttributes.Public | TypeAttributes.Class);
            service.SetCustomAttribute(new CustomAttributeBuilder(typeof(WebServiceAttribute).GetConstructor(Type.EmptyTypes)!, Array.Empty<object>()));
            service.DefineDefaultConstructor(MethodAttributes.Public);
            return service;
        }

        private static ModuleBuilder NewModule()
        {
            string name = "Hostile.WebServices." + Guid.NewGuid().ToString("N");
            return AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name), AssemblyBuilderAccess.Run).DefineDynamicModule(name);
        }
    }
}
