namespace Bam.Generators.Tests.TestBases
{
    /// <summary>
    /// A base class outside the generated namespace, so it is not a table of its own: its properties become columns of
    /// each table that derives from it, as <c>CompositeKey</c> does for keyed audit POCOs.
    /// </summary>
    public abstract class TestKeyedBase
    {
        public string CompositeKey { get; set; } = null!;
    }
}
