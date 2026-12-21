using System.IO;
using UnityEditor;
using UnityEngine;

namespace SkyCastle.EditorTools
{
    /// <summary>가로로 이어 붙여 쓰는 그림(water*, grid_*, part_*, ramp_*)은 Single + Full Rect로 가져온다. Tight면 Tiled 모드에서 한 장만 그려진다.</summary>
    public sealed class TiledSpriteImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 4;

        private void OnPreprocessTexture()
        {
            var name = Path.GetFileName(assetPath);
            if (!name.StartsWith("water") && !name.StartsWith("grid_") && !name.StartsWith("part_") && !name.StartsWith("ramp_"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.spriteImportMode = SpriteImportMode.Single; // 씬이 Single 스프라이트로 참조한다
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
