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
        // Des fractions entières : chaque gros pixel couvre exactement 2, 3 ou 4 pixels de l'écran. À 0,75 ou 0,34,
        // certains étaient plus gros que d'autres et l'image scintillait en mouvement.
        static readonly float[] Scales = { 1f, 1f / 2f, 1f / 3f, 1f / 4f };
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
            _share = 1f;
        }

        static float _share = 1f;
        /// <summary>Réglage « Qualité » au plus bas : l'image est calculée plus petite encore.</summary>
        public static float Share
        {
            get => _share;
            set { if (Mathf.Approximately(value, _share)) return; _share = value; Apply(); }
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
            urp.renderScale = Level > 0 ? Scales[Level] : _share; // pixelisée, l'image est déjà légère : on garde la fraction entière
            urp.upscalingFilter = Level > 0 ? UpscalingFilterSelection.Point : _share < 1f ? UpscalingFilterSelection.FSR : _originalFilter;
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
