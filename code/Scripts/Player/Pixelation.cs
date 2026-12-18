using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Réglage « Pixelisation » (style rétro, à la R.E.P.O.) : l'image est calculée en plus basse résolution puis
    /// agrandie sans lissage (gros pixels nets). 0 = aucune, 1 = petite, 2 = moyenne, 3 = forte.
    /// Enregistré dans les préférences. Dans l'éditeur, le réglage du projet est remis à la sortie du mode Play.
    /// </summary>
    public static class Pixelation
    {
        const string Key = "hdn_pixelisation";
        public static readonly string[] Names = { "Aucune", "Petite", "Moyenne", "Forte" };
        static readonly float[] Scales = { 1f, 0.75f, 0.5f, 0.34f };
        public const int Default = 1;

        static int _level = -1;
        static float _originalScale = -1f;
        static UpscalingFilterSelection _originalFilter;

        public static int Level
        {
            get { if (_level < 0) _level = Mathf.Clamp(PlayerPrefs.GetInt(Key, Default), 0, Scales.Length - 1); return _level; }
            set
            {
                value = Mathf.Clamp(value, 0, Scales.Length - 1);
                if (value == Level) return;
                _level = value;
                PlayerPrefs.SetInt(Key, value);
                Apply();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _level = -1;
            _originalScale = -1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            Apply();
            Application.quitting += Restore;
        }

        static void Apply()
        {
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset urp) return;
            if (_originalScale < 0f)
            {
                _originalScale = urp.renderScale;
                _originalFilter = urp.upscalingFilter;
            }
            urp.renderScale = Scales[Level];
            urp.upscalingFilter = Level == 0 ? _originalFilter : UpscalingFilterSelection.Point;
        }

        /// <summary>Remet le réglage du projet (sinon l'éditeur garderait la pixelisation dans l'asset URP).</summary>
        static void Restore()
        {
            if (_originalScale < 0f || GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset urp) return;
            urp.renderScale = _originalScale;
            urp.upscalingFilter = _originalFilter;
        }
    }
}
