using System.Reflection;
using System.Text.Json;
using ToneWin.Windows.Models;

namespace ToneWin.Windows.Services;

public sealed class ToneCatalogService
{
    private const string EmbeddedCatalogName = "ToneWin.Windows.Resources.tone_catalog.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ToneCatalog LoadBundledCatalog()
    {
        using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedCatalogName);
        if (stream is null)
        {
            throw new InvalidOperationException("The bundled tone catalog resource could not be found.");
        }

        return Deserialize(stream);
    }

    private static ToneCatalog Deserialize(Stream stream)
    {
        ToneCatalogJson? catalog = JsonSerializer.Deserialize<ToneCatalogJson>(stream, SerializerOptions);
        if (catalog is null)
        {
            throw new InvalidOperationException("The tone catalog file was empty.");
        }

        return new ToneCatalog(
            catalog.Fdma ?? [],
            catalog.Tdma ?? []);
    }

    private sealed class ToneCatalogJson
    {
        public List<ToneDefinition>? Fdma { get; init; }

        public List<ToneDefinition>? Tdma { get; init; }
    }
}
