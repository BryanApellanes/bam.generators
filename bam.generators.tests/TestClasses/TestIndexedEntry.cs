using Bam.Data;
using Bam.Generators.Tests.TestBases;

namespace Bam.Generators.Tests.TestClasses
{
    /// <summary>
    /// Declares every form of index bam.generators#43 carries to the DAO: a unique index on an inherited column through a
    /// class-level declaration, a two-column class-level index, and a property-level index with a sort order.
    /// </summary>
    [Index(nameof(CompositeKey), Unique = true)]
    [Index(nameof(ActorHandle), nameof(TimeUtc), Name = "ix_entry_by_actor", ColumnOrders = new[] { SortOrder.Ascending, SortOrder.Descending })]
    public class TestIndexedEntry : TestKeyedBase
    {
        public ulong Id { get; set; }

        public string ActorHandle { get; set; } = null!;

        public DateTime TimeUtc { get; set; }

        [Index(Order = SortOrder.Descending)]
        public string Fingerprint { get; set; } = null!;
    }
}
