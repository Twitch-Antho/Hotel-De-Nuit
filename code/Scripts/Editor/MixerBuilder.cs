using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Crée l'AudioMixer du jeu : Assets/_HotelDeNuit/Resources/Audio/HotelDeNuit.mixer, avec les groupes
    /// Voix, Jeu et Musique sous Master, et les volumes exposés VolVoix, VolJeu, VolMusique (lus par GameMixer).
    /// Unity n'a pas d'API publique pour créer un mixer (et l'API interne change d'une version à l'autre) :
    /// on écrit directement le fichier .mixer (format texte YAML de Unity), puis on l'importe.
    /// </summary>
    public static class MixerBuilder
    {
        const string Folder = "Assets/_HotelDeNuit/Resources/Audio";
        const string MixerPath = Folder + "/HotelDeNuit.mixer";

        [MenuItem("Hotel de Nuit/Audio/Créer l'AudioMixer (Master, Voix, Jeu, Musique)")]
        public static void Build()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (existing != null && existing.GetFloat("VolVoix", out _) && existing.GetFloat("VolJeu", out _) && existing.GetFloat("VolMusique", out _))
            {
                Debug.Log("[Hotel de Nuit] AudioMixer déjà présent : " + MixerPath);
                return;
            }
            if (existing != null) AssetDatabase.DeleteAsset(MixerPath); // incomplet : on le refait

            if (!AssetDatabase.IsValidFolder("Assets/_HotelDeNuit/Resources")) AssetDatabase.CreateFolder("Assets/_HotelDeNuit", "Resources");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_HotelDeNuit/Resources", "Audio");

            static string Id() => Guid.NewGuid().ToString("N");
            var groups = new[] { ("Master", ""), ("Voix", "VolVoix"), ("Jeu", "VolJeu"), ("Musique", "VolMusique") };
            var groupIds = new string[groups.Length];
            var volumeIds = new string[groups.Length];
            for (int i = 0; i < groups.Length; i++) { groupIds[i] = Id(); volumeIds[i] = Id(); }
            const long Mixer = 24100000, Snapshot = 24500006;
            long GroupFile(int i) => 24300002 + i * 10;
            long EffectFile(int i) => 24400004 + i * 10;

            var y = new StringBuilder();
            y.Append("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
            y.Append($"--- !u!241 &{Mixer}\nAudioMixerController:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n")
             .Append("  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_Name: HotelDeNuit\n  m_OutputGroup: {fileID: 0}\n")
             .Append($"  m_MasterGroup: {{fileID: {GroupFile(0)}}}\n  m_Snapshots:\n  - {{fileID: {Snapshot}}}\n  m_StartSnapshot: {{fileID: {Snapshot}}}\n")
             .Append("  m_SuspendThreshold: -80\n  m_EnableSuspend: 1\n  m_UpdateMode: 0\n  m_ExposedParameters:\n");
            for (int i = 1; i < groups.Length; i++) y.Append($"  - guid: {volumeIds[i]}\n    name: {groups[i].Item2}\n");
            y.Append("  m_AudioMixerGroupViews:\n  - guids:\n");
            foreach (var g in groupIds) y.Append($"    - {g}\n");
            y.Append("    name: View\n  m_CurrentViewIndex: 0\n").Append($"  m_TargetSnapshot: {{fileID: {Snapshot}}}\n");

            for (int i = 0; i < groups.Length; i++)
            {
                y.Append($"--- !u!243 &{GroupFile(i)}\nAudioMixerGroupController:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n")
                 .Append($"  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_Name: {groups[i].Item1}\n  m_AudioMixer: {{fileID: {Mixer}}}\n")
                 .Append($"  m_GroupID: {groupIds[i]}\n");
                if (i == 0)
                {
                    y.Append("  m_Children:\n");
                    for (int c = 1; c < groups.Length; c++) y.Append($"  - {{fileID: {GroupFile(c)}}}\n");
                }
                else y.Append("  m_Children: []\n");
                y.Append($"  m_Volume: {volumeIds[i]}\n  m_Pitch: {Id()}\n  m_Send: 00000000000000000000000000000000\n")
                 .Append($"  m_Effects:\n  - {{fileID: {EffectFile(i)}}}\n  m_UserColorIndex: 0\n  m_Mute: 0\n  m_Solo: 0\n  m_BypassEffects: 0\n");
                y.Append($"--- !u!244 &{EffectFile(i)}\nAudioMixerEffectController:\n  m_ObjectHideFlags: 3\n  m_CorrespondingSourceObject: {{fileID: 0}}\n")
                 .Append("  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_Name: \n")
                 .Append($"  m_EffectID: {Id()}\n  m_EffectName: Attenuation\n  m_MixLevel: {Id()}\n  m_Parameters: []\n")
                 .Append("  m_SendTarget: {fileID: 0}\n  m_EnableWetMix: 0\n  m_Bypass: 0\n");
            }
            y.Append($"--- !u!245 &{Snapshot}\nAudioMixerSnapshotController:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n")
             .Append($"  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_Name: Snapshot\n  m_AudioMixer: {{fileID: {Mixer}}}\n")
             .Append($"  m_SnapshotID: {Id()}\n  m_FloatValues: {{}}\n  m_TransitionOverrides: {{}}\n");

            File.WriteAllText(MixerPath, y.ToString(), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(MixerPath, ImportAssetOptions.ForceUpdate);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            bool ok = mixer != null && mixer.GetFloat("VolVoix", out _) && mixer.GetFloat("VolJeu", out _) && mixer.GetFloat("VolMusique", out _);
            if (ok) Debug.Log("[Hotel de Nuit] AudioMixer créé : " + MixerPath + " (Voix, Jeu, Musique ; VolVoix, VolJeu, VolMusique)");
            else Debug.LogError("[Hotel de Nuit] AudioMixer créé mais incomplet. À la main : Create > Audio Mixer « HotelDeNuit » dans " + Folder +
                                ", groupes Voix / Jeu / Musique sous Master, clic droit sur Volume > Expose, puis renommer en VolVoix / VolJeu / VolMusique.");
        }
    }
}
