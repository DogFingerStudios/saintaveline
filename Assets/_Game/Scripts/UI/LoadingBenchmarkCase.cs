// AI: LoadingBenchmarkCase changes only selected active flags in a temporary text copy of Game.unity.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SaintAveline.UI
{
    public sealed class LoadingBenchmarkCase
    {
        private readonly Func<string, bool> _matches;
        private readonly string _field;

        public string Name { get; }

        private LoadingBenchmarkCase(string name, Func<string, bool> matches = null, string field = "m_Enabled")
        {
            Name = name;
            _matches = matches;
            _field = field;
        }

        private static LoadingBenchmarkCase Group(string name)
        {
            return new LoadingBenchmarkCase(name, block => block.StartsWith("!u!1 ") &&
                block.Contains($"\n  m_Name: {name}\n"), "m_IsActive");
        }

        public static IEnumerable<LoadingBenchmarkCase> Create(string source, string crossingScript, string settlementScript)
        {
            // AI: Only directly serialized GameObjects are edited. Never rewrite prefab assets or links.
            var blocks = source.Replace("\r\n", "\n").Split(new[] { "\n--- " }, StringSplitOptions.None);
            bool HasScript(string block, string guid) => block.Contains($"m_Script: {{fileID: 11500000, guid: {guid},");
            var settlementIds = new HashSet<string>(blocks.Where(block => HasScript(block, settlementScript))
                .Select(block => Regex.Match(block, @"m_GameObject: \{fileID: (\d+)\}").Groups[1].Value));
            yield return new LoadingBenchmarkCase("Baseline");
            yield return new LoadingBenchmarkCase("Zone crossings", block => HasScript(block, crossingScript));
            yield return Group("AI Navigation");
            yield return new LoadingBenchmarkCase("Terrain foliage", block => block.StartsWith("!u!218 "), "m_DrawTreesAndFoliage");
            yield return new LoadingBenchmarkCase("Terrain colliders", block => block.StartsWith("!u!154 "));
            yield return new LoadingBenchmarkCase("Terrain rendering", block => block.StartsWith("!u!218 "));
            yield return new LoadingBenchmarkCase("Settlement groups", block => block.StartsWith("!u!1 ") &&
                settlementIds.Contains(Regex.Match(block, @"^!u!1 &(\d+)\n").Groups[1].Value), "m_IsActive");
            yield return Group("== WILDLIFE ==");
            yield return Group("== ROAD SYSTEM ==");
            yield return new LoadingBenchmarkCase("Repeat baseline");
        }

        public string Prepare(string source, out int changed)
        {
            changed = 0;
            if (_matches == null)
            {
                return source;
            }
            var blocks = source.Replace("\r\n", "\n").Split(new[] { "\n--- " }, StringSplitOptions.None);
            string flag = $"\n  {_field}: 1\n";
            for (int i = 0; i < blocks.Length; i++)
            {
                if (!_matches(blocks[i]))
                {
                    continue;
                }
                string block = blocks[i] + "\n";
                if (block.Contains(flag))
                {
                    blocks[i] = block.Replace(flag, $"\n  {_field}: 0\n").Substring(0, blocks[i].Length);
                    changed++;
                }
            }
            if (changed == 0)
            {
                throw new InvalidDataException($"No active targets found for {Name}. Check the saved Game scene.");
            }
            string result = string.Join("\n--- ", blocks);
            return source.Contains("\r\n") ? result.Replace("\n", "\r\n") : result;
        }
    }
}
#endif
