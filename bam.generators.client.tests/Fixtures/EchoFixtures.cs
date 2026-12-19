using Bam.Server;

namespace Bam.Generators.Client.Tests.Fixtures
{
    /// <summary>Interface used to exercise Interface generation mode.</summary>
    public interface IEchoService
    {
        string Echo(string message);
    }

    /// <summary>A [WebService] with virtual sync, async, and void methods — valid for Subclass mode.</summary>
    [WebService]
    public class EchoService : IEchoService
    {
        public virtual string Echo(string message) => message;

        public virtual global::System.Threading.Tasks.Task<int> AddAsync(int a, int b) =>
            global::System.Threading.Tasks.Task.FromResult(a + b);

        public virtual void Ping()
        {
        }
    }

    /// <summary>A [WebService] whose method is NOT virtual — Subclass mode must reject it.</summary>
    [WebService]
    public class SealedEchoService
    {
        public string Echo(string message) => message;
    }

    /// <summary>A [WebService] that overloads Echo. The /invoke host finds a method by name alone, so generation must reject it (bam.generators#49).</summary>
    [WebService]
    public class OverloadedEchoService
    {
        public virtual string Echo(string message) => message;

        public virtual string Echo(string message, int times) => string.Concat(global::System.Linq.Enumerable.Repeat(message, times));

        public virtual void Ping()
        {
        }
    }

    /// <summary>A base type with a public Echo, so a derived [WebService] that declares its own Echo is overloaded on the host.</summary>
    public class EchoBase
    {
        public string Echo(int number) => number.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>A [WebService] whose only Echo overload is inherited (bam.generators#49).</summary>
    [WebService]
    public class InheritedOverloadEchoService : EchoBase
    {
        public virtual string Echo(string message) => message;
    }

    /// <summary>A [WebService] whose Echo is overloaded by a static method; the host finds both (bam.generators#49).</summary>
    [WebService]
    public class StaticOverloadEchoService
    {
        public virtual string Echo(string message) => message;

        public static string Echo(int number) => number.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>A [WebService] whose Echo is overloaded by a generic method; the host finds both (bam.generators#49).</summary>
    [WebService]
    public class GenericOverloadEchoService
    {
        public virtual string Echo(string message) => message;

        public virtual string Echo<T>(T value) => value?.ToString() ?? string.Empty;
    }

    /// <summary>A base type whose Echo(string) a derived [WebService] hides with the same signature.</summary>
    public class HiddenEchoBase
    {
        public string Echo(string message) => "base " + message;
    }

    /// <summary>A [WebService] that hides a base Echo with the same signature; the host resolves the derived one, so generation accepts it.</summary>
    [WebService]
    public class HidingEchoService : HiddenEchoBase
    {
        public new virtual string Echo(string message) => message;
    }

    /// <summary>A plain type with no [WebService] — generation must reject it.</summary>
    public class NotAWebService
    {
        public virtual void Foo()
        {
        }
    }
}
