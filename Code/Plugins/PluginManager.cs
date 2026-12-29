// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using UnityEngine;

namespace ModernBox
{
    internal class PluginInfo
    {
        public string name, author, version, description, description_ua, folder, error;
        public bool enabled = true;
    }

    internal class PluginManager : MonoBehaviour
    {
        internal static readonly List<PluginInfo> Plugins = new List<PluginInfo>();
        internal static string Root => Path.Combine(Mod.Info.Path, "Plugins");
        private static List<MetadataReference> _references;
        private float _timer;

        private void Update()
        {
            if ((_timer += Time.unscaledDeltaTime) < 0.5f) return;
            _timer = 0f;
            try { PluginSkins.Scan(); }
            catch (Exception e) { ModernBoxLogger.Error("[Plugins] Scan: " + e); }
        }

        internal static void LoadAll()
        {
            Directory.CreateDirectory(Root);
            foreach (string folder in Directory.GetDirectories(Root))
            {
                var info = new PluginInfo { name = Path.GetFileName(folder) };
                try
                {
                    info = PluginContent.Read<PluginInfo>(folder, "plugin.json") ?? info;
                    info.folder = folder;
                    info.name = info.name ?? Path.GetFileName(folder);
                    Plugins.Add(info);
                    if (!info.enabled) continue;
                    PluginContent.Load(info);
                    LoadCode(info);
                }
                catch (Exception e)
                {
                    info.error = (e as ReflectionTypeLoadException)?.LoaderExceptions.FirstOrDefault()?.Message ?? e.Message;
                    if (!Plugins.Contains(info)) Plugins.Add(info);
                    ModernBoxLogger.Error($"[Plugins] {info.name}: {e}");
                }
            }
            ModernBoxLogger.Log("[Plugins] Loaded: " + Plugins.Count);
        }

        private static void LoadCode(PluginInfo info)
        {
            var assemblies = Directory.GetFiles(info.folder, "*.dll").Select(Assembly.LoadFrom).ToList();
            string code = Path.Combine(info.folder, "Code");
            if (Directory.Exists(code))
            {
                string[] sources = Directory.GetFiles(code, "*.cs", SearchOption.AllDirectories);
                if (sources.Length > 0) assemblies.Add(Compile(info, sources));
            }
            foreach (Type type in assemblies.SelectMany(a => a.GetTypes()))
            {
                if (type.IsAbstract || !typeof(IModernBoxPlugin).IsAssignableFrom(type)) continue;
                ((IModernBoxPlugin)Activator.CreateInstance(type)).OnLoad(new PluginContext { Folder = info.folder, Name = info.name });
            }
        }

        private static Assembly Compile(PluginInfo info, string[] sources)
        {
            var trees = sources.Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), path: f, encoding: Encoding.UTF8));
            var compilation = CSharpCompilation.Create("MBPlugin_" + Path.GetFileName(info.folder), trees, References(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            using (var stream = new MemoryStream())
            {
                var result = compilation.Emit(stream);
                if (!result.Success)
                    throw new Exception(string.Join("\n", result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Take(5).Select(d => d.ToString())));
                return Assembly.Load(stream.ToArray());
            }
        }

        private static List<MetadataReference> References()
        {
            if (_references != null) return _references;
            string mods = Path.Combine(Application.streamingAssetsPath, "mods");
            string nml = Path.Combine(mods, "NML");
            string self = Assembly.GetExecutingAssembly().GetName().Name;
            var files = Directory.GetFiles(Path.Combine(Application.dataPath, "Managed"), "*.dll")
                .Concat(Directory.GetFiles(Path.Combine(nml, "Assemblies"), "*.dll"))
                .Concat(new[] { Path.Combine(mods, "NeoModLoader.dll") })
                .Concat(Directory.GetFiles(Path.Combine(nml, "CompiledMods"), "*.dll").Where(f => Path.GetFileNameWithoutExtension(f) == self))
                .Where(File.Exists)
                .GroupBy(Path.GetFileName)
                .Select(g => g.First());
            return _references = files.Select(f => (MetadataReference)MetadataReference.CreateFromFile(f)).ToList();
        }
    }
}
