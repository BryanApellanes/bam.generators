namespace Bam.Generators;

/// <summary>
/// File-system <see cref="IServiceClientTargetResolver"/>: writes <c>{ServiceName}Client.cs</c> under the root directory.
/// Mirrors <c>FsDaoTargetStreamResolver</c>.
/// </summary>
public class FsServiceClientTargetResolver : IServiceClientTargetResolver
{
    /// <inheritdoc />
    public Stream GetTargetClientStream(Func<string, Stream>? targetResolver, string rootDirectory, Type serviceType)
    {
        string fileName = $"{serviceType.Name}Client.cs";
        if (targetResolver != null)
        {
            return targetResolver(fileName);
        }

        Directory.CreateDirectory(rootDirectory);
        return new FileStream(Path.Combine(rootDirectory, fileName), FileMode.Create, FileAccess.Write);
    }
}
