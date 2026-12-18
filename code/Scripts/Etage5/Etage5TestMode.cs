using System.Collections;
using HotelDeNuit.Game;
using HotelDeNuit.Voice;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace HotelDeNuit.Etage5
{
    /// <summary>
    /// Mode test de l'Étage 5 : appuyer sur Play dans la scène de l'étage lance une vraie partie en solo
    /// (hôte local), avec le vrai joueur (HUD, inventaire, E pour interagir), le GameManager au Level 5
    /// et les règles de l'étage (Etage5Game). Pas de menu, pas de boutique : on est directement dans la fouille.
    /// </summary>
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public class Etage5TestMode : MonoBehaviour
    {
        public GameObject playerPrefab;
        public NetworkObject gameManagerPrefab;
        public NetworkObject floorGamePrefab;
        public GameObject[] networkPrefabs;
        public ushort port = 7790;

        IEnumerator Start()
        {
            var nm = GetComponent<NetworkManager>();
            var transport = GetComponent<UnityTransport>();
            nm.NetworkConfig.NetworkTransport = transport;
            nm.NetworkConfig.PlayerPrefab = playerPrefab;
            var prefabs = nm.NetworkConfig.Prefabs;
            void Register(GameObject p) { if (p != null && !prefabs.Contains(p)) nm.AddNetworkPrefab(p); }
            Register(playerPrefab);
            if (networkPrefabs != null) foreach (var p in networkPrefabs) Register(p);
            Register(floorGamePrefab != null ? floorGamePrefab.gameObject : null);
            var fleur = floorGamePrefab != null ? floorGamePrefab.GetComponent<Etage5Game>().fleurPrefab : null;
            Register(fleur != null ? fleur.gameObject : null);
            // La scène de test n'est pas dans le build : pas de gestion des scènes par Netcode (tout est déjà chargé).
            nm.NetworkConfig.EnableSceneManagement = false;
            nm.NetworkConfig.ConnectionApproval = true;
            nm.ConnectionApprovalCallback = Approve;
            transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");
            if (!nm.StartHost())
            {
                Debug.LogError("[Hotel de Nuit] Mode test de l'étage 5 : impossible de lancer l'hôte (port " + port + " occupé ?)");
                yield break;
            }
            VoiceRelay.Register(nm);
            Instantiate(gameManagerPrefab).Spawn();
            if (floorGamePrefab != null) Instantiate(floorGamePrefab).Spawn();
            yield return null;
            yield return null;

            // Directement la fouille du Level 5 (les « bouts de carte » du GameManager comptent les graines plantées).
            // Le GameManager peut mettre une frame ou deux à se déclarer.
            GameManager gm = null;
            for (int i = 0; i < 120 && (gm = GameManager.Instance) == null; i++) yield return null;
            if (gm == null)
            {
                Debug.LogError("[Hotel de Nuit] Mode test : le GameManager n'est pas apparu.");
                yield break;
            }
            Debug.Log("[Hotel de Nuit] Mode test : GameManager prêt, lancement de l'étage 5.");
            gm.Level.Value = 5;
            gm.MapPieces.Value = 0;
            gm.StartFloorNow(); // pas de bout de carte dans les coffres ici (voir GameManager.FillContainers)
            Debug.Log("[Hotel de Nuit] Mode test : Étage 5 lancé (hôte solo).");
        }

        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.Approved = true;
            response.CreatePlayerObject = true;
            var layout = LevelLayout.Instance;
            if (layout == null || layout.playerSpawnPoints == null || layout.playerSpawnPoints.Length == 0) return;
            var nm = GetComponent<NetworkManager>();
            var point = layout.playerSpawnPoints[nm.ConnectedClientsIds.Count % layout.playerSpawnPoints.Length];
            response.Position = point.position;
            response.Rotation = point.rotation;
        }
    }
}
