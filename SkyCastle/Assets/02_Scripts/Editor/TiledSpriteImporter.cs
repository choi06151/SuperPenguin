using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SkyCastle.EditorTools
{
    /// <summary>가로로 이어 붙여 쓰는 그림(water*, part_*, ramp_*, slide_*, punch_*, gear_*, track_*, region_*, prop_*, wing_*, meal_*, shape_loop, sky_*, fx_*, look_*, zone_*, deco_*, badge_*, icon_*, pen_*)은 Single + Full Rect로 가져온다. Tight면 Tiled 모드에서 한 장만 그려진다.</summary>
    public sealed class TiledSpriteImporter : AssetPostprocessor
    {
        private static readonly string[] Prefixes =
        {
            "water", "part_", "ramp_", "slide_", "punch_", "gear_", "track_", "region_", "prop_", "wing_", "meal_", "shape_loop", "sky_", "fx_", "look_", "zone_", "deco_", "badge_", "shape_gap", "icon_", "pen_",
        };

        public override uint GetVersion() => 15;

        private void OnPreprocessTexture()
        {
            var name = Path.GetFileName(assetPath);
            if (!Array.Exists(Prefixes, name.StartsWith))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.spriteImportMode = SpriteImportMode.Single; // 씬이 Single 스프라이트로 참조한다
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            if (name == "ramp_back.png" || name == "ramp_front.png")
            {
                importer.wrapModeU = TextureWrapMode.Repeat; // 점프대 띠는 길이만큼 가로로 반복한다
                importer.wrapModeV = TextureWrapMode.Clamp;
            }
        }
    }
}
