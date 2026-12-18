UnityEditor.AssetDatabase.Refresh();
const string path = "Assets/UI/Fonts/PixelFont.asset";
var font = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Font>("Assets/UI/Fonts/PressStart2P-Regular.ttf");
if (font == null) throw new System.Exception("Pixel font did not import.");
var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.TextCore.Text.FontAsset>(path);
if (asset == null)
{
    asset = UnityEngine.TextCore.Text.FontAsset.CreateFontAsset(font);
    asset.name = "PixelFont";
    UnityEditor.AssetDatabase.CreateAsset(asset, path);
    if (asset.material != null && !UnityEditor.AssetDatabase.Contains(asset.material)) UnityEditor.AssetDatabase.AddObjectToAsset(asset.material, asset);
    foreach (var texture in asset.atlasTextures)
        if (texture != null && !UnityEditor.AssetDatabase.Contains(texture)) UnityEditor.AssetDatabase.AddObjectToAsset(texture, asset);
}
asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 /:[]∞АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя", out string missing);
UnityEditor.EditorUtility.SetDirty(asset);
UnityEditor.AssetDatabase.SaveAssets();
return new { font = asset.name, missing };
