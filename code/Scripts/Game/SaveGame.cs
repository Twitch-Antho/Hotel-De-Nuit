using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Les parties sauvegardées, sur l'ordinateur de l'hôte : un petit fichier par partie.
    /// Une nouvelle partie a son propre fichier : elle n'efface jamais une ancienne.
    /// </summary>
    public static class SaveGame
    {
        public const int Version = 1;
        /// <summary>Parties proposées dans le camion (les plus récentes).</summary>
        public const int Shown = 3;

        [Serializable]
        public class Member
        {
            public string name = "";
            public List<int> items = new();
            public int batHits;
        }

        [Serializable]
        public class Data
        {
            public int version = Version;
            public string id = "";
            public long savedAt; // heure UTC
            public int level = 1, mapPieces, money;
            public int stamina, health;
            public bool extraRooms, serverRoom, sequelDisk, mineDisk, fromGarden;
            /// <summary>Étage où viendra le Cinquième Déménageur (0 : jamais ou déjà vu ; -1 : partie d'avant son arrivée).</summary>
            public int fifth = -1;
            public List<Member> crew = new();

            public string Label => $"Reprendre L{level} · {money} $ · {new DateTime(savedAt, DateTimeKind.Utc).ToLocalTime():dd/MM HH'h'mm}";
        }

        static string _folder;
        static List<Data> _list;

        /// <summary>Dossier des sauvegardes (les tests en utilisent un autre).</summary>
        public static string Folder
        {
            get => _folder ?? Path.Combine(Application.persistentDataPath, "Parties");
            set { _folder = value; _list = null; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _folder = null; _list = null; }

        /// <summary>Les parties lisibles, la plus récente d'abord.</summary>
        public static IReadOnlyList<Data> Recent
        {
            get
            {
                if (_list != null) return _list;
                var found = new List<Data>();
                try
                {
                    if (Directory.Exists(Folder))
                        foreach (var file in Directory.GetFiles(Folder, "*.json"))
                        {
                            var data = Read(file);
                            if (data != null) found.Add(data);
                        }
                }
                catch (Exception e) { Debug.LogWarning("[Sauvegarde] Dossier illisible : " + e.Message); }
                return _list = found.OrderByDescending(d => d.savedAt).Take(Shown).ToList();
            }
        }

        /// <summary>Un fichier abîmé ou d'une version plus récente du jeu est ignoré, jamais effacé.</summary>
        static Data Read(string file)
        {
            try
            {
                var data = JsonUtility.FromJson<Data>(File.ReadAllText(file));
                return data != null && data.version <= Version && data.level >= 1 && !string.IsNullOrEmpty(data.id) ? data : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Sauvegarde] {Path.GetFileName(file)} illisible : {e.Message}");
                return null;
            }
        }

        public static bool Write(Data data)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string file = Path.Combine(Folder, data.id + ".json"), fresh = file + ".tmp";
                // D'abord à côté, puis à la place : une coupure de courant ne laisse pas un fichier à moitié écrit.
                File.WriteAllText(fresh, JsonUtility.ToJson(data, true));
                if (File.Exists(file)) File.Replace(fresh, file, null);
                else File.Move(fresh, file);
                _list = null;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Sauvegarde] Écriture impossible : " + e.Message);
                return false;
            }
        }
    }
}
