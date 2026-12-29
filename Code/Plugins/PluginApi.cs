// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ModernBox
{
    public interface IModernBoxPlugin
    {
        void OnLoad(PluginContext context);
    }

    public class PluginSkin
    {
        public string Id, Tip;
        public Sprite Sprite;
        public Dictionary<string, float> Stats = new Dictionary<string, float>();
        public Func<Actor, bool> Match;
    }

    public class PluginContext
    {
        public string Folder { get; internal set; }
        public string Name { get; internal set; }

        public void Log(string message) => ModernBoxLogger.Log($"[Plugin:{Name}] {message}");

        public void RegisterSkin(PluginSkin skin) => PluginSkins.Register(skin);

        public Sprite LoadSprite(string file, Vector2 pivot)
        {
            string path = Path.Combine(Folder, file ?? "");
            if (!File.Exists(path) && Directory.Exists(Folder))
            {
                string[] found = Directory.GetFiles(Folder, Path.GetFileName(path), SearchOption.AllDirectories);
                if (found.Length > 0) path = found[0];
            }
            if (!File.Exists(path)) { Log("PNG not found: " + path); return null; }
            var texture = new Texture2D(2, 2) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            if (!texture.LoadImage(File.ReadAllBytes(path))) { Log("PNG could not be decoded: " + path); return null; }
            Log($"PNG loaded: {path} ({texture.width}x{texture.height}, {texture.filterMode})");
            float pixelsPerUnit = Mathf.Max(1f, Mathf.Max(texture.width, texture.height) / 24f);
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, pixelsPerUnit);
        }

        public Sprite GameSprite(Vector2 pivot, params string[] paths)
        {
            foreach (string path in paths)
            {
                Sprite sprite = Resources.Load<Sprite>(path) ?? SpriteTextureLoader.getSprite(path);
                if (sprite == null)
                {
                    Sprite[] frames = Resources.LoadAll<Sprite>(path);
                    if (frames.Length > 0) sprite = frames[0];
                }
                if (sprite != null) return Sprite.Create(sprite.texture, sprite.textureRect, pivot, 1f);
            }
            Log("Sprite not found: " + string.Join(", ", paths));
            return null;
        }
    }
}
