using UnityEditor;

internal sealed class MusicImporter : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Music/", System.StringComparison.Ordinal)) return;
        var importer = (AudioImporter)assetImporter;
        var settings = importer.defaultSampleSettings;
        settings.loadType = UnityEngine.AudioClipLoadType.Streaming;
        importer.defaultSampleSettings = settings;
    }
}
