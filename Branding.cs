using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using ColossalFramework;
using ColossalFramework.Globalization;
using UnityEngine;

namespace NetworkExpansion3
{
    /// <summary>
    /// Re-brands the 76 road assets of this set at runtime.
    ///
    /// Workshop assets get the prefab name "&lt;publishedFileId&gt;.&lt;AssetName&gt;", so the set is
    /// identified by its file ids, not by loose name matching. Prefab names are serialized into
    /// saves and are never touched; only the NET_TITLE locale entry is overridden, which makes the
    /// roads panel show a single "NE3 - ..." family while saves and blueprints stay valid.
    /// </summary>
    public static class Branding
    {
        internal const string DefaultPrefix = "NE3 \u00b7 ";
        internal const int ExpectedRoads = 76;

        /// <summary>Published file ids of the 76 road assets shipped with this item.</summary>
        private static readonly string[] RoadIds =
        {
            "2555135939", "2555133659", "2555137185", "2555138288", "2584874917", "2486222368",
            "2486223323", "2486224264", "2501998463", "2583122177", "2581681292", "2587176444",
            "2585001403", "2578687857", "2631797651", "2578950635", "2584528259", "2583482914",
            "2583505058", "2576522837", "2486225082", "2486226154", "2486227331", "2576525166",
            "2576530397", "2576530002", "2576529682", "2486228489", "2486229244", "2486230011",
            "2583394094", "2582450241", "2590546818", "2501997608", "2584930973", "2576804675",
            "2584861246", "2584528888", "2576529159", "2576525950", "2576853311", "2576527216",
            "2576527859", "2576528620", "2576524520", "2576524080", "2611669394", "2611671261",
            "2612244207", "2611699426", "2576526949", "2576528203", "2717603794", "2855185526",
            "2919776000", "2927485652", "2927584876", "2929661696", "2929662203", "2929662832",
            "2929663475", "2929664252", "2936372601", "2962960838", "3044057392", "3044058558",
            "3050567740", "3050568650", "3050568122", "3050568426", "3084884599", "3155092507",
            "3155091652", "3253968710", "3268058369", "3311879874",
        };

        private static HashSet<string> _ids;
        private static bool _done;
        private static int _frames;
        private static int _lastCount = -1;

        internal static bool Done { get { return _done; } }

        private static HashSet<string> Ids
        {
            get
            {
                if (_ids == null)
                {
                    _ids = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < RoadIds.Length; i++) _ids.Add(RoadIds[i]);
                }
                return _ids;
            }
        }

        internal static string Prefix
        {
            get
            {
                try
                {
                    string path = Path.Combine(ModPath, "brand.txt");
                    if (File.Exists(path))
                    {
                        string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                        if (lines.Length > 0)
                        {
                            string s = lines[0].Trim('\uFEFF', ' ', '\t', '\r', '\n');
                            if (s.Length > 0) return s + " ";
                        }
                    }
                }
                catch { }
                return DefaultPrefix;
            }
        }

        internal static string ModPath
        {
            get
            {
                var candidates = new List<string>();
                try
                {
                    Assembly asm = typeof(Branding).Assembly;
                    if (!string.IsNullOrEmpty(asm.Location))
                        candidates.Add(Path.GetDirectoryName(asm.Location));
                    if (!string.IsNullOrEmpty(asm.CodeBase))
                        candidates.Add(Path.GetDirectoryName(new Uri(asm.CodeBase).LocalPath));
                }
                catch { }

                try
                {
                    string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    candidates.Add(Path.Combine(local,
                        @"Colossal Order\Cities_Skylines\Addons\Mods\NetworkExpansion3"));
                }
                catch { }

                for (int i = 0; i < candidates.Count; i++)
                {
                    string c = candidates[i];
                    if (string.IsNullOrEmpty(c)) continue;
                    try
                    {
                        if (File.Exists(Path.Combine(c, "brand.txt"))) return c;
                        if (Directory.Exists(c) && Directory.Exists(Path.Combine(c, "Mods")) == false
                            && c.EndsWith("NetworkExpansion3", StringComparison.OrdinalIgnoreCase))
                            return c;
                    }
                    catch { }
                }

                for (int i = 0; i < candidates.Count; i++)
                    if (!string.IsNullOrEmpty(candidates[i])) return candidates[i];
                return AppDomain.CurrentDomain.BaseDirectory ?? ".";
            }
        }

        /// <summary>Elevation markers the asset author appends to each road variant.</summary>
        private static readonly string[] ElevMarks = { "Elevated", "Bridge", "Slope", "Tunnel" };

        /// <summary>
        /// "Busway Elevated0" / "Busway_Tunnel1" / "Busway_Data" -> "Busway".
        /// All elevation variants of one road must show the same menu title.
        /// </summary>
        private static string StripVariant(string d)
        {
            bool changed = true;
            while (changed && d.Length > 0)
            {
                changed = false;
                for (int i = 0; i < ElevMarks.Length && !changed; i++)
                {
                    for (int sep = 0; sep < 2 && !changed; sep++)
                    {
                        string tail = (sep == 0 ? " " : "_") + ElevMarks[i];
                        if (d.Length > tail.Length && d.EndsWith(tail, StringComparison.Ordinal))
                        {
                            d = d.Substring(0, d.Length - tail.Length);
                            changed = true;
                        }
                        else
                        {
                            for (int k = 0; k <= 9 && !changed; k++)
                            {
                                string t2 = tail + k;
                                if (d.Length > t2.Length && d.EndsWith(t2, StringComparison.Ordinal))
                                {
                                    d = d.Substring(0, d.Length - t2.Length);
                                    changed = true;
                                }
                            }
                        }
                    }
                }
            }
            return d.Trim();
        }

        /// <summary>"2486222368.Busway_Data" -> ("2486222368", "Busway", true)</summary>
        private static bool Split(string name, out string id, out string display, out bool isData)
        {
            id = null; display = null; isData = false;
            if (string.IsNullOrEmpty(name)) return false;

            int dot = name.IndexOf('.');
            if (dot <= 0 || dot >= name.Length - 1) return false;

            id = name.Substring(0, dot);
            if (!Ids.Contains(id)) return false;

            string d = name.Substring(dot + 1);
            if (d.EndsWith("_Data", StringComparison.Ordinal))
            {
                d = d.Substring(0, d.Length - 5);
                isData = true;
            }
            d = StripVariant(d);
            if (d.Length == 0) return false;
            display = d;
            return true;
        }

        internal static void TryApply(string why)
        {
            if (_done)
            {
                // A level load can rebuild the locale table, which drops our overrides.
                // Re-brand on every "level" pass; a finished "update" pass just returns.
                if (why != "level") return;
                Locale.Reset();
                _done = false;
                _lastCount = -1;
            }
            if (why == "update" && (++_frames % 30) != 0) return;

            int total = 0;
            List<NetInfo> roads = Gather(out total);
            if (roads.Count == 0) return;   // assets not registered yet

            string prefix = Prefix;
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var branded = new HashSet<string>(StringComparer.Ordinal);
            var sample = new List<string>();
            var titles = new Dictionary<string, string>(StringComparer.Ordinal);
            int injected = 0;

            // Pass 1: pick one display name per asset. The "<name>_Data" holder carries the
            // asset's real title, while its elevation variants often reuse a shorter name
            // ("Busway Elevated0" for the asset "Busway with Grass"), so _Data wins.
            for (int i = 0; i < roads.Count; i++)
            {
                string id, display;
                bool isData;
                if (!Split(roads[i].name, out id, out display, out isData)) continue;
                seenIds.Add(id);
                if (isData || !titles.ContainsKey(id)) titles[id] = display;
            }

            // Pass 2: brand every prefab of the asset with that title.
            for (int i = 0; i < roads.Count; i++)
            {
                NetInfo info = roads[i];
                string id, display;
                bool isData;
                if (!Split(info.name, out id, out display, out isData)) continue;

                string name;
                if (!titles.TryGetValue(id, out name)) name = display;

                string title = prefix + name;
                if (Locale.Inject("NET_TITLE[" + info.name + "]", title)) injected++;
                // A few assets only ship the "<name>_Data" holder; their menu entry may be
                // looked up under the bare name, so seed that key as well.
                if (isData) Locale.Inject("NET_TITLE[" + id + "." + name + "]", title);
                Locale.Inject("NET_DESC[" + info.name + "]",
                    "Part of the Network Expansion 3 road set (" + ExpectedRoads + " roads).");
                branded.Add(id);
                if (sample.Count < 3 && !isData) sample.Add(name);
            }

            _done = branded.Count >= ExpectedRoads;
            if (branded.Count == _lastCount) return;
            _lastCount = branded.Count;
            if (branded.Count == 0) return;

            Debug.Log("[NE3] road set detected: " + branded.Count + "/" + ExpectedRoads
                      + " roads (" + roads.Count + " prefabs, " + injected + " titles) branded as \""
                      + prefix + "...\" via " + why
                      + (branded.Count < ExpectedRoads
                          ? " - " + (ExpectedRoads - branded.Count) + " missing, check Content Manager > Assets"
                          : ""));
            if (sample.Count > 0)
                Debug.Log("[NE3] sample: " + string.Join(" | ", sample.ToArray()));
        }

        private static List<NetInfo> Gather(out int total)
        {
            var list = new List<NetInfo>();
            total = 0;
            try
            {
                int count = PrefabCollection<NetInfo>.LoadedCount();
                total = count;
                for (int i = 0; i < count; i++)
                {
                    NetInfo info = PrefabCollection<NetInfo>.GetLoaded((uint)i);
                    if (info == null) continue;
                    string name = info.name;
                    string id, display;
                    bool isData;
                    if (Split(name, out id, out display, out isData)) list.Add(info);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NE3] prefab collection read failed: " + e.Message);
            }
            return list;
        }

        /// <summary>Dumps every NetInfo prefab name to ne3_diag.txt next to the DLL.</summary>
        internal static void Diagnose(string why)
        {
            try
            {
                int count = PrefabCollection<NetInfo>.LoadedCount();
                var sb = new StringBuilder();
                sb.AppendLine("why=" + why + " NetInfo prefabs=" + count);
                for (int i = 0; i < count; i++)
                {
                    NetInfo info = PrefabCollection<NetInfo>.GetLoaded((uint)i);
                    if (info == null) continue;
                    string id, display;
                    bool isData;
                    bool hit = Split(info.name, out id, out display, out isData);
                    sb.AppendLine((hit ? "N\t" : (info.m_isCustomContent ? "C\t" : "V\t")) + info.name);
                }
                string path = Path.Combine(ModPath, "ne3_diag.txt");
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                Debug.Log("[NE3] diag written: " + path + " (" + count + " prefabs)");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NE3] diag failed: " + e.Message);
            }
        }
    }

    /// <summary>
    /// Writes locale overrides through reflection, so a game patch that renames the API degrades
    /// to "no rename" instead of a crash.
    /// </summary>
    internal static class Locale
    {
        private static bool _init;
        private static object _locale;
        private static MethodInfo _add;
        private static MethodInfo _override;
        private static Type _keyType;
        private static IDictionary _strings;
        private static int _warned;
        private static readonly HashSet<string> _done = new HashSet<string>();

        private static void Init()
        {
            if (_init) return;
            _init = true;
            try
            {
                FieldInfo sf = typeof(LocaleManager).GetField("m_Locale",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (sf != null) _locale = sf.GetValue(null);

                if (_locale == null)
                {
                    PropertyInfo pi = typeof(LocaleManager).GetProperty("instance",
                        BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);
                    object mgr = pi != null ? pi.GetValue(null, null) : null;
                    if (mgr == null)
                    {
                        FieldInfo fi = typeof(LocaleManager).GetField("m_instance",
                            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                        if (fi != null) mgr = fi.GetValue(null);
                    }
                    if (mgr != null)
                    {
                        FieldInfo lf = typeof(LocaleManager).GetField("m_Locale",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (lf != null) _locale = lf.GetValue(mgr);
                    }
                }
                if (_locale == null) { Debug.LogWarning("[NE3] locale object not found"); return; }

                Type lt = _locale.GetType();
                for (Type t = lt; t != null && _add == null; t = t.BaseType)
                {
                    MethodInfo[] ms = t.GetMethods(
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                        | BindingFlags.DeclaredOnly);
                    for (int i = 0; i < ms.Length; i++)
                    {
                        MethodInfo m = ms[i];
                        if (m.Name != "AddLocalizedString") continue;
                        ParameterInfo[] ps = m.GetParameters();
                        // two real overload shapes exist: (string, string) and (Locale.Key, string)
                        if (ps.Length == 2 && ps[1].ParameterType == typeof(string))
                        {
                            _add = m;
                            if (ps[0].ParameterType == typeof(string)) break;
                        }
                    }
                }
                if (_add != null) Debug.Log("[NE3] locale override ready (" + lt.FullName + ")");
                else Debug.LogWarning("[NE3] AddLocalizedString not found on " + lt.FullName
                    + " - names stay vanilla");

                // Key type: whatever AddLocalizedString takes, else the nested Locale.Key.
                if (_add != null) _keyType = _add.GetParameters()[0].ParameterType;
                if (_keyType == null) _keyType = lt.GetNestedType("Key",
                    BindingFlags.Public | BindingFlags.NonPublic);

                // Last-resort sink: Locale's own string table (Dictionary<Key, string>).
                for (Type t = lt; t != null && _strings == null; t = t.BaseType)
                {
                    FieldInfo f = t.GetField("m_LocalizedStrings",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                        | BindingFlags.DeclaredOnly);
                    if (f == null) continue;
                    try { _strings = f.GetValue(_locale) as IDictionary; } catch { }
                }

                // Fallback: Locale.SetOverriddenLocalizedStrings(string id, string value)
                MethodInfo[] statics = lt.GetMethods(BindingFlags.Static | BindingFlags.Public
                    | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int i = 0; i < statics.Length; i++)
                {
                    MethodInfo m = statics[i];
                    if (m.Name != "SetOverriddenLocalizedStrings") continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 2 && ps[0].ParameterType == typeof(string)
                        && ps[1].ParameterType == typeof(string))
                    {
                        _override = m;
                        break;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NE3] locale init failed: " + e.Message);
            }
        }

        internal static bool Inject(string key, string value)
        {
            Init();
            if (_locale == null || (_add == null && _override == null && _strings == null)) return false;
            if (!_done.Add(key)) return true;

            object keyArg = null;
            if (_keyType != null)
            {
                try { keyArg = Activator.CreateInstance(_keyType, new object[] { key }); }
                catch (Exception e) { Note(key, e); }
            }

            if (_add != null)
            {
                try
                {
                    ParameterInfo[] ps = _add.GetParameters();
                    object a0 = ps[0].ParameterType == typeof(string) ? (object)key : keyArg;
                    if (a0 != null)
                    {
                        object[] args = new object[ps.Length];
                        args[0] = a0;
                        args[1] = value;
                        for (int i = 2; i < ps.Length; i++)
                            args[i] = ps[i].ParameterType.IsValueType
                                ? Activator.CreateInstance(ps[i].ParameterType) : null;
                        _add.Invoke(_locale, args);
                        return true;
                    }
                }
                catch (Exception e) { Note(key, e); }
            }

            if (_override != null)
            {
                try
                {
                    _override.Invoke(null, new object[] { key, value });
                    return true;
                }
                catch (Exception e) { Note(key, e); }
            }

            // Straight write into Locale's string table - works even for keys the game's own
            // AddLocalizedString refuses (the "_Data" prefabs of a few assets hit that case).
            if (_strings != null && keyArg != null)
            {
                try
                {
                    _strings[keyArg] = value;
                    return true;
                }
                catch (Exception e) { Note(key, e); }
            }

            _done.Remove(key);
            return false;
        }

        /// <summary>Drop the "already injected" marks so a level load re-applies titles.</summary>
        internal static void Reset()
        {
            _done.Clear();
        }

        private static void Note(string key, Exception e)
        {
            if (_warned >= 3) return;
            _warned++;
            Exception real = e is TargetInvocationException && e.InnerException != null
                ? e.InnerException : e;
            Debug.LogWarning("[NE3] title skipped for " + key + ": " + real.Message);
        }
    }
}
