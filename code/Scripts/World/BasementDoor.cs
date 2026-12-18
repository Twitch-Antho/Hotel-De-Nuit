using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Porte du sous-sol (Level 4) : verrouillée pour toujours, personne ne passe. La toucher (E) déclenche,
    /// pour ce joueur seulement, la cinématique de 3 secondes de ce qui attend en bas.
    /// </summary>
    public class BasementDoor : MonoBehaviour, IInteractable
    {
        public AudioSource audioSource;
        [Tooltip("Porte qui résiste (choc métallique du pack Horror Elements).")]
        public AudioClip rattle;
        float _lastTry = -100f;

        public string GetPrompt(PlayerNetwork player) =>
            BasementCinematic.IsPlaying ? null : "Ouvrir la porte du sous-sol";

        public void Interact(PlayerNetwork player)
        {
            if (Time.time - _lastTry < 4f) return;
            _lastTry = Time.time;
            // La poignée résiste, les chaînes s'entrechoquent... puis la vision.
            if (audioSource != null) audioSource.PlayOneShot(rattle != null ? rattle : ProceduralAudio.Clang(), 0.8f);
            BasementCinematic.Play();
        }
    }
}
