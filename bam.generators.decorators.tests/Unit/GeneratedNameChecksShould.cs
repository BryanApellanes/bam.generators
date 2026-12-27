using Bam.DependencyInjection;
using Bam.Generators.Decorators.Tests.Fixtures;
using Bam.Test;

namespace Bam.Generators.Decorators.Tests.Unit
{
    /// <summary>
    /// Every name written into generated source is checked first (bam.generators#7): namespace segments, type
    /// names and generic parameter names, in <see cref="CSharpTypeName"/>, so every generator gets the check.
    /// </summary>
    [UnitTestMenu("Generated name checks Should", Selector = "gncs")]
    public class GeneratedNameChecksShould : UnitTestMenuContainer
    {
        public GeneratedNameChecksShould(ServiceRegistry serviceRegistry) : base(serviceRegistry)
        {
        }

        [UnitTest]
        public void RefuseANamespaceThatIsNotAnIdentifier()
        {
            When.A<GeneratedNameChecksShould>("decorates an interface in a namespace no C# source could declare", this, test =>
            {
                // Only the interface carries the namespace; the decorator's own namespace comes from the
                // implementation, so this is CSharpTypeName's check and not the model's.
                HostilePair pair = HostileNames.Pair(HostileNames.Namespace + ".IHostile");
                return new RefusalOutcome(DecoratorRefusal(pair), RendererRefusal(pair.Interface));
            })
            .TheTest
            .ShouldPass<RefusalOutcome>((because, outcome) =>
            {
                because.ItsTrue("the decorator is refused with a DecoratorGenerationException", outcome.Decorator != null, "nothing was refused");
                because.ItsTrue("the message names the offending segment", outcome.Decorator?.Contains($"Namespace segment '{HostileNames.Namespace}'") == true, outcome.Decorator);
                because.ItsTrue("CSharpTypeName refuses it too", outcome.Renderer?.Contains($"Namespace segment '{HostileNames.Namespace}'") == true, outcome.Renderer);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RefuseATypeNameThatIsNotAnIdentifier()
        {
            When.A<GeneratedNameChecksShould>("decorates an interface whose name no C# source could declare", this, test =>
            {
                HostilePair pair = HostileNames.Pair("Hostile." + HostileNames.TypeName);
                HostilePair nestedParameter = HostileNames.PairTaking(HostileNames.Nested("Inner Type"));
                return new TypeRefusalOutcome(DecoratorRefusal(pair), RendererRefusal(pair.Interface), DecoratorRefusal(nestedParameter));
            })
            .TheTest
            .ShouldPass<TypeRefusalOutcome>((because, outcome) =>
            {
                because.ItsTrue("the decorator is refused with a DecoratorGenerationException", outcome.Decorator != null, "nothing was refused");
                because.ItsTrue("the message names the offending type name", outcome.Decorator?.Contains("Type name 'IHostile\"; class X {} //'") == true, outcome.Decorator);
                because.ItsTrue("CSharpTypeName refuses it too", outcome.Renderer?.Contains("Type name 'IHostile\"; class X {} //'") == true, outcome.Renderer);
                because.ItsTrue("a nested type used as a parameter type is checked level by level", outcome.NestedParameter?.Contains("Type name 'Inner Type' of 'Hostile.Outer'") == true, outcome.NestedParameter);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RefuseAGenericParameterThatIsNotAnIdentifier()
        {
            When.A<GeneratedNameChecksShould>("decorates a generic method whose parameter name no C# source could declare", this, test =>
            {
                HostilePair pair = HostileNames.PairWithGenericMethod(HostileNames.GenericParameter);
                return new RefusalOutcome(DecoratorRefusal(pair), RendererRefusal(HostileNames.GenericClass(HostileNames.GenericParameter)));
            })
            .TheTest
            .ShouldPass<RefusalOutcome>((because, outcome) =>
            {
                because.ItsTrue("the decorator is refused with a DecoratorGenerationException", outcome.Decorator != null, "nothing was refused");
                because.ItsTrue("the message names the offending parameter", outcome.Decorator?.Contains($"Generic parameter name '{HostileNames.GenericParameter}'") == true, outcome.Decorator);
                because.ItsTrue("CSharpTypeName refuses a type's generic parameter too", outcome.Renderer?.Contains($"Generic parameter name '{HostileNames.GenericParameter}'") == true, outcome.Renderer);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RefuseNamesHoldingFormatCharacters()
        {
            When.A<GeneratedNameChecksShould>("decorates types and members whose names hold characters the compiler drops", this, test =>
            {
                HostilePair typeName = HostileNames.Pair("Hostile." + HostileNames.FormatCharacterTypeName);
                HostilePair memberName = HostileNames.PairWithMethod(HostileNames.FormatCharacterMemberName);
                return new FormatCharacterOutcome(DecoratorRefusal(typeName), RendererRefusal(typeName.Interface), DecoratorRefusal(memberName), CSharpTypeName.IsIdentifier("IEcho"));
            })
            .TheTest
            .ShouldPass<FormatCharacterOutcome>((because, outcome) =>
            {
                because.ItsTrue("a type name holding U+202E is refused, escaped in the message", outcome.TypeName?.Contains("Type name 'IEc\\u202eho'") == true, outcome.TypeName);
                because.ItsTrue("CSharpTypeName refuses it too", outcome.Renderer?.Contains("Type name 'IEc\\u202eho'") == true, outcome.Renderer);
                because.ItsTrue("a member name holding U+200B is refused, escaped in the message", outcome.MemberName?.Contains("Member name 'Ru\\u200bn'") == true, outcome.MemberName);
                because.ItsTrue("the same name without the character is an identifier", outcome.PlainIsIdentifier);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void CheckEveryShapeOfAType()
        {
            When.A<GeneratedNameChecksShould>("names arrays, pointers, by-refs and generic arguments of a hostile type", this, test =>
            {
                Type hostile = HostileNames.Class(HostileNames.Namespace + ".Thing");
                return new ShapeOutcome(
                    RendererRefusal(hostile.MakeArrayType()) != null,
                    RendererRefusal(hostile.MakeArrayType(2)) != null,
                    RendererRefusal(hostile.MakePointerType()) != null,
                    RendererRefusal(hostile.MakeByRefType()) != null,
                    RendererRefusal(typeof(List<>).MakeGenericType(hostile)) != null,
                    RendererRefusal(HostileNames.Class("Hostile.Tick`x")) != null,
                    RendererRefusal(HostileNames.Class("Hostile.Tick`")) != null,
                    RendererRefusal(HostileNames.Class("Hostile.Tick`1\n")) != null);
            })
            .TheTest
            .ShouldPass<ShapeOutcome>((because, outcome) =>
            {
                because.ItsTrue("an array of it is refused", outcome.Array);
                because.ItsTrue("a multi-dimensional array of it is refused", outcome.Matrix);
                because.ItsTrue("a pointer to it is refused", outcome.Pointer);
                because.ItsTrue("a by-ref to it is refused", outcome.ByRef);
                because.ItsTrue("a generic argument of it is refused", outcome.GenericArgument);
                because.ItsTrue("an arity tick followed by anything but digits is refused", outcome.NotDigits);
                because.ItsTrue("a bare arity tick is refused", outcome.BareTick);
                because.ItsTrue("an arity followed by more text is refused", outcome.TrailingText);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void NotEchoHugeInputWhenRefusing()
        {
            When.A<GeneratedNameChecksShould>("refuses a long namespace segment holding a line break", this, test =>
            {
                // Reflection.Emit caps a full type name at 1,024 characters; Bounded is shown past that too.
                string huge = "Line\nBreak" + new string('x', 900);
                HostilePair pair = HostileNames.Pair(huge + ".IHostile");
                return new BoundedOutcome(DecoratorRefusal(pair) ?? string.Empty, CSharpTypeName.Bounded(new string('y', 20000), 1024));
            })
            .TheTest
            .ShouldPass<BoundedOutcome>((because, outcome) =>
            {
                because.ItsTrue("it is refused", outcome.Message.Contains("Namespace segment 'Line\\u000aBreak"), outcome.Message.Length > 300 ? outcome.Message.Substring(0, 300) : outcome.Message);
                because.ItsTrue("the message is bounded", outcome.Message.Length < 3000, $"length: {outcome.Message.Length}");
                because.ItsTrue("the quoted segment is cut short and its length noted", outcome.Message.Contains("... (910 characters)'"), outcome.Message.Length > 300 ? outcome.Message.Substring(0, 300) : outcome.Message);
                because.ItsTrue("no line break is echoed", !outcome.Message.Contains('\n'));
                because.ItsTrue("a name past the bound is cut short wherever it is shown", outcome.Bounded == new string('y', 1024) + "... (20000 characters)", $"length: {outcome.Bounded.Length}");
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void LeaveTheOutputForValidNamesUnchanged()
        {
            // The checked-in fixtures (GeneratedDecoratorShould.MatchWhatTheGeneratorProducesToday) pin the whole
            // decorator, doc comments included; this pins each shape the renderer walks.
            After.Setup(reg =>
            {
                reg.For<DecoratorModel>().Use(new DecoratorModel(typeof(IBoxService<EchoService>), null));
            })
            .When<DecoratorModel>("names valid types of every shape", model =>
            {
                return new UnchangedOutcome(
                    CSharpTypeName.Of(typeof(Dictionary<string, int>.KeyCollection[])),
                    CSharpTypeName.Of(typeof(int*)),
                    CSharpTypeName.Of(typeof(List<int>).MakeByRefType()),
                    CSharpTypeName.Of(typeof(Dictionary<,>)),
                    CSharpTypeName.Of(typeof(CSharpTypeNameShould.Outer.Inner)),
                    model.InterfaceSimpleName,
                    model.ImplementationSimpleName,
                    model.Namespace,
                    model.InterfaceName);
            })
            .TheTest
            .ShouldPass<UnchangedOutcome>((because, outcome) =>
            {
                because.ItsTrue("a nested type of a generic, in an array", outcome.NestedArray == "global::System.Collections.Generic.Dictionary<global::System.String, global::System.Int32>.KeyCollection[]", outcome.NestedArray);
                because.ItsTrue("a pointer", outcome.Pointer == "global::System.Int32*", outcome.Pointer);
                because.ItsTrue("a by-ref names its element", outcome.ByRef == "global::System.Collections.Generic.List<global::System.Int32>", outcome.ByRef);
                because.ItsTrue("an open generic names its parameters", outcome.OpenGeneric == "global::System.Collections.Generic.Dictionary<TKey, TValue>", outcome.OpenGeneric);
                because.ItsTrue("a nested type", outcome.Nested == "global::Bam.Generators.Decorators.Tests.Unit.CSharpTypeNameShould.Outer.Inner", outcome.Nested);
                because.ItsTrue("the doc-comment name is the metadata name, tick kept, as before", outcome.InterfaceSimpleName == typeof(IBoxService<EchoService>).Name, outcome.InterfaceSimpleName);
                because.ItsTrue("an interface-only decorator documents the interface for both", outcome.ImplementationSimpleName == outcome.InterfaceSimpleName, outcome.ImplementationSimpleName);
                because.ItsTrue("the namespace is unchanged", outcome.Namespace == "Bam.Generators.Decorators.Tests.Fixtures.Decorators", outcome.Namespace);
                because.ItsTrue("the interface name is unchanged", outcome.InterfaceName == "global::Bam.Generators.Decorators.Tests.Fixtures.IBoxService<global::Bam.Generators.Decorators.Tests.Fixtures.EchoService>", outcome.InterfaceName);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        private static string? DecoratorRefusal(HostilePair pair)
        {
            try
            {
                DecoratorModel model = new DecoratorModel(pair.Interface, pair.Implementation);
                return null;
            }
            catch (DecoratorGenerationException ex)
            {
                return ex.Message;
            }
        }

        private static string? RendererRefusal(Type type)
        {
            try
            {
                CSharpTypeName.Of(type);
                return null;
            }
            catch (InvalidGeneratedNameException ex)
            {
                return ex.Message;
            }
        }

        private sealed record RefusalOutcome(string? Decorator, string? Renderer);

        private sealed record TypeRefusalOutcome(string? Decorator, string? Renderer, string? NestedParameter);

        private sealed record FormatCharacterOutcome(string? TypeName, string? Renderer, string? MemberName, bool PlainIsIdentifier);

        private sealed record ShapeOutcome(bool Array, bool Matrix, bool Pointer, bool ByRef, bool GenericArgument, bool NotDigits, bool BareTick, bool TrailingText);

        private sealed record BoundedOutcome(string Message, string Bounded);

        private sealed record UnchangedOutcome(string NestedArray, string Pointer, string ByRef, string OpenGeneric, string Nested, string InterfaceSimpleName, string ImplementationSimpleName, string Namespace, string InterfaceName);
    }
}
