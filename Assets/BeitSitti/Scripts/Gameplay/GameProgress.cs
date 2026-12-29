using System.Collections.Generic;

namespace BeitSitti.Gameplay
{
    /// <summary>تقدّم اللعب (شو تعلّم اللاعب، وأي ذكريات رجعت). بينحفظ تلقائياً بـ SaveSystem، و«حكاية جديدة» بتمسحه.</summary>
    public static class GameProgress
    {
        static readonly HashSet<string> flags = new HashSet<string>();
        public static bool Has(string k) => flags.Contains(k);
        public static void Set(string k) { if (flags.Add(k)) SaveSystem.Autosave(); }
        public static int MemoriesFound { get { int n = 0; foreach (var f in flags) if (f.StartsWith("memory_") && !f.EndsWith("_told")) n++; return n; } }
        public static IEnumerable<string> All => flags;
        public static void Clear() => flags.Clear();
        public static void LoadFrom(IEnumerable<string> src) { flags.Clear(); if (src != null) foreach (var f in src) flags.Add(f); }
    }
}
