using System.Text.RegularExpressions;
using Bam.Console;
using Bam.Data.Repositories;
using Bam.Data.Schema;
using Bam.DependencyInjection;
using Bam.Generators.Tests.TestClasses;
using Bam.Services;
using Bam.Test;

namespace Bam.Generators.Tests.Unit
{
    /// <summary>
    /// bam.generators#43: [Index] declarations on a POCO reach the generated DAO, so SchemaWriter creates them.
    /// </summary>
    [UnitTestMenu("Indexed DAO generation Should", Selector = "idgut")]
    public class IndexedDaoGenerationShould : UnitTestMenuContainer
    {
        public IndexedDaoGenerationShould(ServiceRegistry serviceRegistry) : base(serviceRegistry)
        {
            Configure(svcRegistry =>
            {
                svcRegistry
                    .For<IDaoCodeWriter>().Use<HandlebarsCSharpDaoCodeWriter>()
                    .For<ISchemaProvider>().Use<SchemaProvider>()
                    .For<IDaoGenerator>().Use<DaoGenerator>()
                    .For<IWrapperGenerator>().Use<HandlebarsWrapperGenerator>()
                    .For<IDaoRepository>().Use<DaoRepository>();
            });
        }

        [UnitTest]
        public void CarryPocoIndexesOntoTheGeneratedDao()
        {
            When.A<HandlebarsSchemaRepositoryGenerator>("generates source for a POCO declaring class-level, inherited and property-level indexes",
                () =>
                {
                    string configPath = RuntimeSettings.GetEntryAssemblyDirectoryFilePathFor("DaoRepoGenerationConfig.yaml");
                    DaoRepoGenerationConfig config = DaoRepoGenerationConfig.ReadFrom(configPath);
                    return new HandlebarsSchemaRepositoryGenerator(config, new ConsoleLogger());
                },
                (generator) =>
                {
                    DirectoryInfo writeTo = new DirectoryInfo(Path.Combine(Path.GetTempPath(), $"bam-generators-index-{Guid.NewGuid():N}"));
                    try
                    {
                        generator.GenerateSource(writeTo.FullName);
                        FileInfo[] files = writeTo.GetFiles("*.cs", SearchOption.AllDirectories);
                        string indexed = string.Join(Environment.NewLine, files.Where(f => f.Name.StartsWith("TestIndexedEntry")).Select(f => File.ReadAllText(f.FullName)));
                        string car = string.Join(Environment.NewLine, files.Where(f => f.Name.StartsWith("TestCar") && !f.Name.Contains("Wrapper")).Select(f => File.ReadAllText(f.FullName)));
                        string all = string.Join(Environment.NewLine, files.Select(f => File.ReadAllText(f.FullName)));
                        return new IndexSourceOutcome(indexed, car, Regex.Matches(all, @"\[Bam\.Data\.Index\(").Count);
                    }
                    finally
                    {
                        writeTo.Refresh();
                        if (writeTo.Exists)
                        {
                            writeTo.Delete(true);
                        }
                    }
                })
            .TheTest
            .ShouldPass<IndexSourceOutcome>((because, _, outcome) =>
            {
                because.ItsTrue("the indexed POCO's DAO was generated", outcome.IndexedSource.Length > 0);
                because.ItsTrue("the class-level unique index on the inherited CompositeKey is on the DAO",
                    outcome.IndexedSource.Contains("[Bam.Data.Index(\"CompositeKey\", Unique = true)]"));
                because.ItsTrue("the two-column class-level index keeps its name and column orders",
                    outcome.IndexedSource.Contains("[Bam.Data.Index(\"ActorHandle\", \"TimeUtc\", Name = \"ix_entry_by_actor\", ColumnOrders = new[] { Bam.Data.SortOrder.Ascending, Bam.Data.SortOrder.Descending })]"));
                because.ItsTrue("the property-level index becomes a one-column index with its order",
                    outcome.IndexedSource.Contains("[Bam.Data.Index(\"Fingerprint\", ColumnOrders = new[] { Bam.Data.SortOrder.Descending })]"));
                because.ItsTrue($"only the indexed POCO's DAO declares indexes ({outcome.IndexAttributeCount} found)", outcome.IndexAttributeCount == 3);
                because.ItsTrue("a DAO with no indexes renders exactly as before: the Table attribute is followed by the class",
                    Regex.IsMatch(outcome.CarSource, @"\[Bam\.Data\.Table\(""TestCar"", ""[^""]+""\)\]\r?\n\tpublic partial class TestCar"));
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        [UnitTest]
        public void RefuseADuplicateOnAUniqueIndexDeclaredOnThePoco()
        {
            string key = 24.RandomLetters();
            string otherKey = key + "x";

            When.A<IDaoRepository>("saves two entries with the same CompositeKey and one with another",
                () => Get<IDaoRepository>(),
                (repo) =>
                {
                    repo.AddType(typeof(TestIndexedEntry));
                    Exception? addType = repo.LastException;
                    TestIndexedEntry? first = repo.Create(new TestIndexedEntry { CompositeKey = key, ActorHandle = "ada", TimeUtc = DateTime.UtcNow, Fingerprint = "a" });
                    string? firstError = first == null ? repo.LastException?.Message : null;
                    // The database refuses this insert (UNIQUE constraint failed). Create doesn't report it yet
                    // (bam.data.repositories#26), so what's stored is the evidence: one row for the key, not two.
                    repo.Create(new TestIndexedEntry { CompositeKey = key, ActorHandle = "bob", TimeUtc = DateTime.UtcNow, Fingerprint = "b" });
                    TestIndexedEntry? other = repo.Create(new TestIndexedEntry { CompositeKey = otherKey, ActorHandle = "cy", TimeUtc = DateTime.UtcNow, Fingerprint = "c" });
                    string? otherError = other == null ? repo.LastException?.Message : null;
                    int stored = repo.Query<TestIndexedEntry>(e => e.CompositeKey == key).Count();
                    int storedOther = repo.Query<TestIndexedEntry>(e => e.CompositeKey == otherKey).Count();
                    return new DuplicateOutcome(addType?.Message, first?.Id ?? 0, firstError, other?.Id ?? 0, otherError, stored, storedOther);
                })
            .TheTest
            .ShouldPass<DuplicateOutcome>((because, _, outcome) =>
            {
                because.ItsTrue("adding the type succeeded: " + outcome.AddType, outcome.AddType == null);
                because.ItsTrue("the first entry was stored: " + outcome.FirstError, outcome.FirstId > 0);
                because.ItsTrue("an entry with another CompositeKey was stored: " + outcome.OtherError, outcome.OtherId > 0);
                because.ItsTrue($"the unique index refused the duplicate: exactly one entry holds the key ({outcome.Stored})", outcome.Stored == 1);
                because.ItsTrue($"the entry with another key is stored too ({outcome.StoredOther})", outcome.StoredOther == 1);
            })
            .SoBeHappy()
            .UnlessItFailed();
        }

        private sealed record IndexSourceOutcome(string IndexedSource, string CarSource, int IndexAttributeCount);

        private sealed record DuplicateOutcome(string? AddType, ulong FirstId, string? FirstError, ulong OtherId, string? OtherError, int Stored, int StoredOther);
    }
}
