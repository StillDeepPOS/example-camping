using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.Extensions.FileProviders;

namespace StillDeep.Examples.Camping.Website.Components;

/// <summary>Computes SRI metadata from the deployed static file, once per application lifetime.</summary>
public sealed class StaticIntegrity(IWebHostEnvironment environment)
{
    private readonly ConcurrentDictionary<string, string> _hashes = new(StringComparer.Ordinal);

    public string? Of(string path) => environment.IsDevelopment()
        ? null
        : _hashes.GetOrAdd(path, Compute, environment.WebRootFileProvider);

    private static string Compute(string path, IFileProvider files)
    {
        IFileInfo file = files.GetFileInfo(path);
        if (!file.Exists || file.IsDirectory)
            throw new FileNotFoundException("The script required for integrity metadata was not found.", path);

        using Stream stream = file.CreateReadStream();
        return "sha384-" + Convert.ToBase64String(SHA384.HashData(stream));
    }
}
