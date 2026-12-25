namespace AiEngineeringLab.Infrastructure.Files.Wikipedia;

/// <summary>What the manifest says about the corpus, after its fields were checked. The SHA-256 is in lowercase.</summary>
public sealed record CorpusManifest(string Sha256, string Source, string Snapshot, string Revision, int Count);
