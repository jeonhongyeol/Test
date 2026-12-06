using UnityEditor;

namespace FirstShrine {
 public sealed class ShrineArtImport : AssetPostprocessor {
  void OnPreprocessTexture(){
   if (!assetPath.StartsWith("Assets/Resources/Game/") && (!assetPath.StartsWith("Assets/Resources/Art/") || !assetPath.EndsWith(".jpg"))) return;
   var importer = (TextureImporter)assetImporter;
   importer.npotScale = TextureImporterNPOTScale.None;
   importer.maxTextureSize = 2048;
   importer.textureCompression = TextureImporterCompression.Uncompressed;
   importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
  }
 }
}
