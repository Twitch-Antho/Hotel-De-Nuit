using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Les fiches d'animation de Claude Design (Resources/Animations/NomDuMonstre_poses.json) : des poses clés
    /// (angles de chaque articulation, en degrés) et des styles de marche. Lues une fois, puis gardées en mémoire.
    /// </summary>
    public class PoseLibrary
    {
        /// <summary>Dans le même ordre que les os de HumanRig.</summary>
        public static readonly string[] Joints =
            { "pelvis", "torso", "head", "hipL", "hipR", "kneeL", "kneeR", "ankleL", "ankleR", "shoulderL", "shoulderR", "elbowL", "elbowR" };
        public const int Count = 13;

        enum Curve : byte { Lisse, Claque, Net }

        public class Clip
        {
            public string name;
            public float duration, impact;
            public bool loop;
            /// <summary>Articulations données par la fiche (les autres gardent la pose du dessous).</summary>
            public readonly bool[] has = new bool[Count];
            /// <summary>La fiche donne aussi les jambes ou le bassin.</summary>
            public bool legs;
            float[] _times;
            Curve[] _curves;
            Quaternion[][] _rotations;
            Vector3[] _pelvis;
            /// <summary>Toutes les données brutes de la fiche, même celles qui ne sont pas des os (épée, rubans, mains, mâchoire...).</summary>
            readonly Dictionary<string, Vector3[]> _fields = new();

            internal void Read(List<object> keys)
            {
                int n = keys.Count;
                _times = new float[n];
                _curves = new Curve[n];
                _rotations = new Quaternion[n][];
                _pelvis = new Vector3[n];
                for (int k = 0; k < n; k++)
                {
                    var key = (Dictionary<string, object>)keys[k];
                    _times[k] = Number(key, "t", 0f);
                    _curves[k] = key.TryGetValue("courbe", out var c) ? (string)c == "claque" ? Curve.Claque : (string)c == "net" ? Curve.Net : Curve.Lisse : Curve.Lisse;
                    _rotations[k] = new Quaternion[Count];
                    for (int j = 0; j < Count; j++)
                    {
                        _rotations[k][j] = k > 0 ? _rotations[k - 1][j] : Quaternion.identity;
                        if (!key.TryGetValue(Joints[j], out var v)) continue;
                        _rotations[k][j] = Quaternion.Euler(Vector(v));
                        has[j] = true;
                        if (j is 0 or (>= 3 and <= 8)) legs = true;
                    }
                    _pelvis[k] = k > 0 ? _pelvis[k - 1] : Vector3.zero;
                    if (key.TryGetValue("pelvisPos", out var p)) { _pelvis[k] = Vector(p); legs = true; }
                    foreach (var field in key)
                    {
                        if (field.Key is "t" or "courbe" || field.Value is not (float or List<object>)) continue;
                        if (!_fields.TryGetValue(field.Key, out var track)) _fields[field.Key] = track = new Vector3[n];
                        // Ce que les clés suivantes ne redisent pas ne bouge pas.
                        var value = field.Value is float number ? new Vector3(number, 0f, 0f) : Vector(field.Value);
                        for (int later = k; later < n; later++) track[later] = value;
                    }
                }
                // Les jambes sont données en bloc : celles qui manquent sont droites.
                if (legs) for (int j = 3; j <= 6; j++) has[j] = true;
                if (legs) has[0] = true;
            }

            /// <summary>La pose à l'instant « time » (s).</summary>
            public void Sample(float time, Quaternion[] rotations, out Vector3 pelvis)
            {
                float k = Between(time, out int a, out int b);
                for (int j = 0; j < Count; j++) rotations[j] = Quaternion.Slerp(_rotations[a][j], _rotations[b][j], k);
                pelvis = Vector3.Lerp(_pelvis[a], _pelvis[b], k);
            }

            /// <summary>La fiche donne-t-elle ce champ dans cette animation ?</summary>
            public bool Has(string field) => _fields.ContainsKey(field);

            /// <summary>Un champ à trois nombres (angles en degrés, position en m...) à l'instant « time ».</summary>
            public Vector3 Vector3At(string field, float time, Vector3 otherwise = default)
            {
                if (!_fields.TryGetValue(field, out var track)) return otherwise;
                float k = Between(time, out int a, out int b);
                return Vector3.Lerp(track[a], track[b], k);
            }

            /// <summary>Un champ à un seul nombre (angle de l'épée, ouverture des ciseaux, bouche...).</summary>
            public float At(string field, float time, float otherwise = 0f) => Has(field) ? Vector3At(field, time).x : otherwise;

            /// <summary>Les deux clés qui entourent « time », et où l'on en est entre elles (0 à 1, courbe comprise).</summary>
            float Between(float time, out int a, out int b)
            {
                if (loop && duration > 0f) time = Mathf.Repeat(time, duration);
                b = 0;
                while (b < _times.Length && _times[b] <= time) b++;
                a = Mathf.Max(0, b - 1);
                b = Mathf.Min(b, _times.Length - 1);
                float k = a == b ? 0f : Mathf.InverseLerp(_times[a], _times[b], time);
                // La courbe de la clé d'arrivée : « claque » accélère jusqu'au bout, « net » saute d'un coup.
                return _curves[b] switch { Curve.Claque => k * k * k, Curve.Net => k >= 1f ? 1f : 0f, _ => k * k * (3f - 2f * k) };
            }
        }

        public class Walk
        {
            public string name;
            public float step = 0.62f, lift, bounce, armSwing, lean, hipRoll, stiffness, headDelay;
            /// <summary>Haut du corps tenu pendant la marche (null : l'articulation suit la marche normale).</summary>
            public readonly Vector3?[] pose = new Vector3?[Count];
            /// <summary>Le seul bras qui balance (vide : les deux).</summary>
            public string freeArm = "";
            /// <summary>Le pas du Chevalier : arrêt à chaque appui (s), chute du bassin sur la jambe d'appui (m), angle de l'épée (degrés).</summary>
            public float hold, drop, sword;
        }

        public float height = 1.8f;
        public readonly Dictionary<string, Clip> clips = new();
        public readonly Dictionary<string, Walk> walks = new();

        static readonly Dictionary<string, PoseLibrary> Loaded = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Loaded.Clear();

        /// <summary>« MaitreHotel » → Resources/Animations/MaitreHotel_poses. Null si la fiche n'est pas là.</summary>
        public static PoseLibrary Load(string monster)
        {
            if (string.IsNullOrEmpty(monster)) return null;
            if (Loaded.TryGetValue(monster, out var library)) return library;
            var file = Resources.Load<TextAsset>("Animations/" + monster + "_poses");
            if (file == null) { Debug.LogWarning("Fiche d'animation introuvable : " + monster); return Loaded[monster] = null; }
            library = new PoseLibrary();
            var root = (Dictionary<string, object>)new Json(file.text).Value();
            library.height = Number(root, "taille", 1.8f);
            foreach (var entry in (Dictionary<string, object>)root["animations"])
            {
                var data = (Dictionary<string, object>)entry.Value;
                if (data.TryGetValue("style", out var style) && style is true) library.walks[entry.Key] = ReadWalk(entry.Key, data);
                else
                {
                    var clip = new Clip
                    {
                        name = entry.Key, duration = Number(data, "duree", 0f), impact = Number(data, "impact", 0f),
                        loop = data.TryGetValue("boucle", out var l) && l is true,
                    };
                    clip.Read((List<object>)data["cles"]);
                    library.clips[entry.Key] = clip;
                }
            }
            return Loaded[monster] = library;
        }

        static Walk ReadWalk(string name, Dictionary<string, object> data)
        {
            var w = new Walk
            {
                name = name,
                step = Number(data, "pas", 0.62f), lift = Number(data, "leve_pied", 0f), bounce = Number(data, "rebond", 0f),
                armSwing = Number(data, "balance_bras", 0f), lean = Number(data, "penche", 0f), hipRoll = Number(data, "roulis_bassin", 0f),
                stiffness = Number(data, "raideur_genou", 0f), headDelay = Number(data, "tete_retard", 0f),
                hold = Number(data, "pause_appui", 0f), drop = Number(data, "chute_appui", 0f),
                freeArm = data.TryGetValue("bras_libre", out var f) ? (string)f : "",
            };
            if (data.TryGetValue("pose_haut", out var pose))
                foreach (var joint in (Dictionary<string, object>)pose)
                {
                    int j = System.Array.IndexOf(Joints, joint.Key);
                    if (j >= 0) w.pose[j] = Vector(joint.Value);
                    else if (joint.Key == "sword" && joint.Value is float angle) w.sword = angle;
                }
            return w;
        }

        static float Number(Dictionary<string, object> data, string key, float otherwise) =>
            data.TryGetValue(key, out var v) && v is float f ? f : otherwise;

        static Vector3 Vector(object v)
        {
            var list = (List<object>)v;
            return new Vector3((float)list[0], (float)list[1], (float)list[2]);
        }

        /// <summary>Lecteur JSON minimal (JsonUtility ne sait pas lire des clés libres).</summary>
        class Json
        {
            readonly string _s;
            int _i;
            public Json(string s) => _s = s;

            char Next()
            {
                while (_i < _s.Length && (char.IsWhiteSpace(_s[_i]) || _s[_i] == '﻿')) _i++;
                return _s[_i];
            }

            public object Value()
            {
                char c = Next();
                if (c == '{')
                {
                    var map = new Dictionary<string, object>();
                    _i++;
                    while (Next() != '}')
                    {
                        if (_s[_i] == ',') { _i++; continue; }
                        string key = Text();
                        Next(); _i++; // « : »
                        map[key] = Value();
                    }
                    _i++;
                    return map;
                }
                if (c == '[')
                {
                    var list = new List<object>();
                    _i++;
                    while (Next() != ']')
                    {
                        if (_s[_i] == ',') { _i++; continue; }
                        list.Add(Value());
                    }
                    _i++;
                    return list;
                }
                if (c == '"') return Text();
                int start = _i;
                while (_i < _s.Length && ",]} \t\r\n".IndexOf(_s[_i]) < 0) _i++;
                string word = _s.Substring(start, _i - start);
                return word switch { "true" => true, "false" => false, "null" => null, _ => (object)float.Parse(word, CultureInfo.InvariantCulture) };
            }

            string Text()
            {
                Next();
                var sb = new System.Text.StringBuilder();
                for (_i++; _s[_i] != '"'; _i++)
                {
                    if (_s[_i] != '\\') { sb.Append(_s[_i]); continue; }
                    _i++;
                    if (_s[_i] == 'u') { sb.Append((char)int.Parse(_s.Substring(_i + 1, 4), NumberStyles.HexNumber)); _i += 4; }
                    else sb.Append(_s[_i] switch { 'n' => '\n', 't' => '\t', _ => _s[_i] });
                }
                _i++;
                return sb.ToString();
            }
        }
    }
}
