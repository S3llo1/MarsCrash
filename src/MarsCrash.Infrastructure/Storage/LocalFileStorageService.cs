using MarsCrash.Application.Abstractions;
using Microsoft.Extensions.Hosting;

namespace MarsCrash.Infrastructure.Storage;

public sealed class LocalFileStorageService(IHostEnvironment env) : IFileStorageService
{
    private string RootPath => Path.Combine(env.ContentRootPath, "App_Data", "Uploads");

    public async Task SaveAsync(string relativePath, Stream content, CancellationToken ct = default)
    {
        var fullPath = ResolveSafePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var fs = File.Create(fullPath);
        await content.CopyToAsync(fs, ct);
    }

    public Task<Stream?> OpenReadAsync(string relativePath, CancellationToken ct = default)
    {
        var fullPath = ResolveSafePath(relativePath);
        if (!File.Exists(fullPath))
            return Task.FromResult<Stream?>(null);

        Stream stream = File.OpenRead(fullPath);
        return Task.FromResult<Stream?>(stream);
    }

    private string ResolveSafePath(string relativePath)
    {
        var clean = relativePath.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
        var combined = Path.GetFullPath(Path.Combine(RootPath, clean));
        if (!combined.StartsWith(Path.GetFullPath(RootPath), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Invalid storage path.");
        return combined;
    }
}