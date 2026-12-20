using System;
using System.Threading;
using Model.Core.GameRules;

namespace Civ2engine.IO
{
    public static class Labels
    {
        private static readonly Lock Lock = new();

        public static string Ok { get; set; } = "Ok";
        public static string Cancel { get; set; } = "Cancel";
        public static string Help { get; set; } = "Help";
        public static string Custom { get; set; } = "Custom";

        public static string[] Items { get; set; }

        public static string For(LabelIndex index)
        {
            if (Items == null)
            {
                throw new InvalidOperationException($"Labels.Items is null when trying to access index {index}. Current path: {_currentPath}");
            }
            return Items[(int)index];
        }
        
        public static string For(LabelIndex index, params string[] strings)
        {
            var label = Items[(int)index];
            if (label == null)
            {
                return "???" + index + "???";
            }
            for (int i = 0; i < strings.Length; i++)
            {
                var rep = "%STRING" + i;
                if (label.Contains(rep))
                {
                    label = label.Replace(rep, strings[i] ?? "null");
                }
            }

            return label.Split("|")[0];
        }

        private static string _currentPath = "";
        
        public static void UpdateLabels(Ruleset? rules)
        {
            var labelPath = rules != null ? Utils.GetFilePath("labels.txt", rules.Paths) : Utils.GetFilePath("labels.txt");
            if (string.IsNullOrWhiteSpace(labelPath)) return;

            lock (Lock)
            {
                if (labelPath == _currentPath) return;

                _currentPath = labelPath;

                // A scenario can have a shorter labels file (an older layout): the labels it lacks come from the base game's file
                var baseLabelPath = rules != null ? Utils.GetFilePath("labels.txt") : null;
                string[]? baseItems = null;
                if (!string.IsNullOrWhiteSpace(baseLabelPath) && baseLabelPath != labelPath)
                {
                    TextFileParser.ParseFile(baseLabelPath, new LabelLoader());
                    baseItems = Items;
                }

                TextFileParser.ParseFile(labelPath, new LabelLoader());

                if (baseItems != null && Items != null && Items.Length < baseItems.Length)
                {
                    var merged = (string[])baseItems.Clone();
                    Array.Copy(Items, merged, Items.Length);
                    Items = merged;
                }
            }
        }
    }
}