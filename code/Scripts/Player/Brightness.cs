using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Réglage « Luminosité » (comme dans beaucoup de jeux d'horreur) : un gamma appliqué par-dessus l'image,
    /// via un Volume global de priorité haute qui ne change QUE le gamma (le reste de l'étalonnage du niveau est gardé).
    /// Valeur de -1 (plus sombre) à +1 (plus clair), 0 = image prévue. Enregistrée dans les préférences.
    /// </summary>
    public static class Brightness
    {
        const string Key = "hdn_luminosite";
        public const float Min = -1f, Max = 1f;

        static float _value;
        static bool _loaded;
        static LiftGammaGain _gamma;

        public static float Value
        {
            get { Load(); return _value; }
            set
            {
                Load();
                value = Mathf.Clamp(value, Min, Max);
                if (Mathf.Approximately(value, _value)) return;
                _value = value;
                PlayerPrefs.SetFloat(Key, value);
                Apply();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _loaded = false;
            _gamma = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            Load();
            Apply();
        }

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _value = PlayerPrefs.GetFloat(Key, 0f);
        }

        static void Apply()
        {
            if (_gamma == null)
            {
                var go = new GameObject("Luminosité (réglage du joueur)");
                Object.DontDestroyOnLoad(go);
                var volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 1000f;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                _gamma = profile.Add<LiftGammaGain>(true);
                _gamma.lift.overrideState = false;
                _gamma.gain.overrideState = false;
                volume.sharedProfile = profile;
            }
            // Le 4e composant du gamma est le décalage global (-1..1) ; on reste doux : ±0,45 au maximum.
            _gamma.gamma.overrideState = true;
            _gamma.gamma.value = new Vector4(1f, 1f, 1f, _value * 0.45f);
        }
    }
}
