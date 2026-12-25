namespace Bam.Generators;

/// <summary>
/// Renders a <see cref="BamServiceClientModel"/> to C# source for a typed BAM service client.
/// </summary>
public interface IServiceClientCodeWriter
{
    /// <summary>Renders the client source for <paramref name="model"/>.</summary>
    string GetSource(BamServiceClientModel model);

    /// <summary>Renders the client source for <paramref name="model"/> and writes it to <paramref name="output"/>.</summary>
    void WriteClient(BamServiceClientModel model, Stream output);
}
