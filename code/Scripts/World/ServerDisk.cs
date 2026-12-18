using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Le disque « CAM 03 » caché dans un tiroir : on le prend, il file dans le lecteur du bureau.
    /// Puis, sur le lecteur : « Lire l'enregistrement » (SecurityFootage le montre à toute l'équipe).
    /// </summary>
    public class ServerDisk : MonoBehaviour, IInteractable
    {
        [Tooltip("Le disque lui-même (il quitte le tiroir pour la fente du lecteur).")]
        public Transform disk;
        [Tooltip("Position du disque une fois inséré (fente du lecteur).")]
        public Transform slot;
        public bool isReader;
        [Tooltip("1 : « CAM 03 – 13/11 » (fin de la V1). 2 : « FOURGON 2 – 14/11 » (après la capture du fantôme, Level 10). 3 : « SAINTE-BARBE – 1911 » (cabinet secret du Level 8).")]
        public int diskNumber = 1;
        public AudioSource audioSource;

        Transform _home;
        Vector3 _homeLocal;
        Quaternion _homeRot;
        float _t;
        bool _wasInserted;
        GameObject _label;

        void Awake()
        {
            if (disk == null || isReader) return;
            _home = disk.parent;
            _homeLocal = disk.localPosition;
            _homeRot = disk.localRotation;
        }

        void Update()
        {
            if (isReader || disk == null || slot == null) return;
            var gm = GameManager.Instance;
            bool inserted = gm != null && (diskNumber == 3 ? gm.MineDiskInserted.Value : diskNumber == 2 ? gm.Disk2Inserted.Value : gm.DiskInserted.Value);
            if (diskNumber >= 2)
            {
                // Le disque du fourgon n'existe qu'après la fin du Level 10 ; celui de la mine, une fois pris au Level 8.
                bool there = gm != null && (diskNumber == 3 ? gm.MineDiskUnlocked.Value : gm.SequelDiskUnlocked.Value);
                string label = diskNumber == 3 ? "SAINTE-BARBE" : "FOURGON";
                foreach (var r in disk.GetComponentsInChildren<Renderer>(true)) r.enabled = there;
                if (_label == null)
                    foreach (var tm in _home.GetComponentsInChildren<TextMesh>(true)) if (tm.name.Contains(label)) _label = tm.gameObject;
                if (_label != null && _label.activeSelf != (there && !inserted)) _label.SetActive(there && !inserted);
                var c = GetComponent<Collider>();
                if (c != null) c.enabled = there && !inserted; // (avant, il restait éteint : le disque du fourgon ne se prenait pas)
                if (!there) return;
            }
            if (inserted && !_wasInserted && audioSource != null) audioSource.PlayOneShot(ProceduralAudio.DoorClose(), 0.35f);
            _wasInserted = inserted;
            _t = Mathf.MoveTowards(_t, inserted ? 1f : 0f, Time.deltaTime * 1.6f);
            if (_t <= 0f) { disk.localPosition = _homeLocal; disk.localRotation = _homeRot; return; }
            // Du tiroir à la fente du lecteur, en petit arc.
            var from = _home.TransformPoint(_homeLocal);
            float s = Mathf.SmoothStep(0f, 1f, _t);
            disk.position = Vector3.Lerp(from, slot.position, s) + Vector3.up * Mathf.Sin(s * Mathf.PI) * 0.35f;
            disk.rotation = Quaternion.Slerp(_home.rotation * _homeRot, slot.rotation, s);
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = !inserted;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return null;
            if (!isReader)
            {
                if (gm.FootagePlaying) return null;
                if (diskNumber == 3)
                    return !gm.MineDiskUnlocked.Value || gm.MineDiskInserted.Value ? null : "Mettre le disque « Sainte-Barbe, 1911 » dans le lecteur";
                if (diskNumber == 2)
                    return !gm.SequelDiskUnlocked.Value || gm.Disk2Inserted.Value || (gm.ServerDrawersOpen.Value & (1 << GameManager.Disk2Drawer)) == 0
                        ? null : "Prendre le disque « FOURGON 2 – 14/11 » (tout neuf) et le mettre dans le lecteur";
                return gm.DiskInserted.Value || (gm.ServerDrawersOpen.Value & (1 << GameManager.DiskDrawer)) == 0
                    ? null : "Prendre le disque « CAM 03 – 13/11 » et le mettre dans le lecteur";
            }
            if (!gm.DiskInserted.Value && !gm.Disk2Inserted.Value && !gm.MineDiskInserted.Value) return "Lecteur de disques (vide)";
            if (gm.FootagePlaying) return null;
            if (gm.MineDiskInserted.Value) return "Lire le film « Sainte-Barbe, 1911 »";
            return gm.Disk2Inserted.Value ? "Lire l'enregistrement du fourgon de police" : "Lire l'enregistrement de la caméra 03";
        }

        public void Interact(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (!isReader) gm.InsertDiskRpc(diskNumber);
            else if (gm.DiskInserted.Value || gm.Disk2Inserted.Value || gm.MineDiskInserted.Value) gm.PlayFootageRpc();
        }
    }

}
