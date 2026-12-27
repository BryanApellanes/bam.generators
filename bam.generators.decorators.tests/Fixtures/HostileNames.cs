using System.Reflection;
using System.Reflection.Emit;

namespace Bam.Generators.Decorators.Tests.Fixtures
{
    /// <summary>
    /// Emits types carrying names no C# source could declare: only IL can carry them, so they are built with
    /// <see cref="AssemblyBuilder"/> rather than written. Each call defines its own assembly.
    /// </summary>
    public static class HostileNames
    {
        /// <summary>A namespace segment that is not an identifier.</summary>
        public const string Namespace = "Hostile Space";

        /// <summary>A type name that is not an identifier.</summary>
        public const string TypeName = "IHostile\"; class X {} //";

        /// <summary>
        /// A type name holding U+202E (right-to-left override), a Unicode format character. SyntaxFacts accepts
        /// it, but the compiler drops it, so the name would bind to <c>IEcho</c>.
        /// </summary>
        public const string FormatCharacterTypeName = "IEc\u202Eho";

        /// <summary>A member name holding U+200B (zero-width space), which the compiler drops: it reads as <c>Run</c>.</summary>
        public const string FormatCharacterMemberName = "Ru\u200Bn";

        /// <summary>A generic parameter name that is not an identifier.</summary>
        public const string GenericParameter = "T> void Run<T";

        private const TypeAttributes PublicInterface = TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract;
        private const MethodAttributes InterfaceMethod = MethodAttributes.Public | MethodAttributes.Abstract | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot;
        private const MethodAttributes ImplementingMethod = MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Final;

        /// <summary>Emits an empty public interface with the given full name.</summary>
        public static Type Interface(string fullName)
        {
            return NewModule().DefineType(fullName, PublicInterface).CreateType();
        }

        /// <summary>Emits an empty public class with the given full name.</summary>
        public static Type Class(string fullName)
        {
            return NewModule().DefineType(fullName, TypeAttributes.Public | TypeAttributes.Class).CreateType();
        }

        /// <summary>
        /// Emits a public interface with the given full name and a public class <c>Hostile.Hostile</c>
        /// implementing it, so only the interface carries the name under test.
        /// </summary>
        public static HostilePair Pair(string interfaceFullName)
        {
            ModuleBuilder module = NewModule();
            Type hostileInterface = module.DefineType(interfaceFullName, PublicInterface).CreateType();
            TypeBuilder implementation = module.DefineType("Hostile.Hostile", TypeAttributes.Public | TypeAttributes.Class);
            implementation.AddInterfaceImplementation(hostileInterface);
            return new HostilePair(hostileInterface, implementation.CreateType());
        }

        /// <summary>
        /// Emits <c>Hostile.IHostile</c> with one method, <c>void Run(T value)</c>, whose parameter type is
        /// <paramref name="parameterType"/>, and a class implementing it.
        /// </summary>
        public static HostilePair PairTaking(Type parameterType)
        {
            ModuleBuilder module = NewModule();
            TypeBuilder interfaceBuilder = module.DefineType("Hostile.IHostile", PublicInterface);
            MethodBuilder abstractRun = interfaceBuilder.DefineMethod("Run", InterfaceMethod, typeof(void), new Type[] { parameterType });
            abstractRun.DefineParameter(1, ParameterAttributes.None, "value");
            Type hostileInterface = interfaceBuilder.CreateType();

            TypeBuilder implementation = module.DefineType("Hostile.Hostile", TypeAttributes.Public | TypeAttributes.Class);
            implementation.AddInterfaceImplementation(hostileInterface);
            MethodBuilder run = implementation.DefineMethod("Run", ImplementingMethod, typeof(void), new Type[] { parameterType });
            run.DefineParameter(1, ParameterAttributes.None, "value");
            run.GetILGenerator().Emit(OpCodes.Ret);
            return new HostilePair(hostileInterface, implementation.CreateType());
        }

        /// <summary>
        /// Emits <c>Hostile.IHostile</c> with one generic method, <c>void Run&lt;T&gt;()</c>, whose generic
        /// parameter is named <paramref name="genericParameter"/>, and a class implementing it.
        /// </summary>
        public static HostilePair PairWithGenericMethod(string genericParameter)
        {
            ModuleBuilder module = NewModule();
            TypeBuilder interfaceBuilder = module.DefineType("Hostile.IHostile", PublicInterface);
            MethodBuilder abstractRun = interfaceBuilder.DefineMethod("Run", InterfaceMethod, typeof(void), Type.EmptyTypes);
            abstractRun.DefineGenericParameters(genericParameter);
            Type hostileInterface = interfaceBuilder.CreateType();

            TypeBuilder implementation = module.DefineType("Hostile.Hostile", TypeAttributes.Public | TypeAttributes.Class);
            implementation.AddInterfaceImplementation(hostileInterface);
            MethodBuilder run = implementation.DefineMethod("Run", ImplementingMethod, typeof(void), Type.EmptyTypes);
            run.DefineGenericParameters(genericParameter);
            run.GetILGenerator().Emit(OpCodes.Ret);
            return new HostilePair(hostileInterface, implementation.CreateType());
        }

        /// <summary>
        /// Emits <c>Hostile.IHostile</c> with one method, <c>void {methodName}()</c>, and a class implementing it.
        /// </summary>
        public static HostilePair PairWithMethod(string methodName)
        {
            ModuleBuilder module = NewModule();
            TypeBuilder interfaceBuilder = module.DefineType("Hostile.IHostile", PublicInterface);
            interfaceBuilder.DefineMethod(methodName, InterfaceMethod, typeof(void), Type.EmptyTypes);
            Type hostileInterface = interfaceBuilder.CreateType();

            TypeBuilder implementation = module.DefineType("Hostile.Hostile", TypeAttributes.Public | TypeAttributes.Class);
            implementation.AddInterfaceImplementation(hostileInterface);
            MethodBuilder method = implementation.DefineMethod(methodName, ImplementingMethod, typeof(void), Type.EmptyTypes);
            method.GetILGenerator().Emit(OpCodes.Ret);
            return new HostilePair(hostileInterface, implementation.CreateType());
        }

        /// <summary>Emits a public class <c>Hostile.Outer</c> holding a public nested class with the given name.</summary>
        public static Type Nested(string nestedName)
        {
            TypeBuilder outer = NewModule().DefineType("Hostile.Outer", TypeAttributes.Public | TypeAttributes.Class);
            TypeBuilder nested = outer.DefineNestedType(nestedName, TypeAttributes.NestedPublic | TypeAttributes.Class);
            outer.CreateType();
            return nested.CreateType();
        }

        /// <summary>Emits a public generic class <c>Hostile.Box`1</c> whose generic parameter has the given name.</summary>
        public static Type GenericClass(string genericParameter)
        {
            TypeBuilder box = NewModule().DefineType("Hostile.Box`1", TypeAttributes.Public | TypeAttributes.Class);
            box.DefineGenericParameters(genericParameter);
            return box.CreateType();
        }

        private static ModuleBuilder NewModule()
        {
            string name = "Hostile.Names." + Guid.NewGuid().ToString("N");
            return AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name), AssemblyBuilderAccess.Run).DefineDynamicModule(name);
        }
    }

    /// <summary>An emitted interface and the class that implements it.</summary>
    public sealed record HostilePair(Type Interface, Type Implementation);
}
