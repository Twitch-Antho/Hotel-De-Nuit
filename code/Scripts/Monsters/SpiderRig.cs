using System;
using System.Collections.Generic;
using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Animation procédurale de l'Araignée (purement visuelle, calculée sur chaque PC).
    ///
    /// Chaque patte cherche elle-même où poser sa main : au plafond, ou sur un mur
    /// si un mur se trouve sur son chemin. Une patte ne peut donc plus traverser un mur :
    /// elle s'y agrippe. Les pattes avancent par petits pas, en deux groupes alternés
    /// (comme une vraie araignée), et chaque patte plie son genou du côté libre.
    /// Le corps est aussi repoussé visuellement quand l'araignée frôle un mur.
    /// </summary>
    public class SpiderRig : MonoBehaviour
    {
        [Serializable]
        public class Leg
        {
            [Tooltip("Point d'attache de la patte sur le corps.")]
            public Transform shoulder;
            public Transform upper;
            public Transform lower;
            public Transform knee;
            [Tooltip("La main (pivot au poignet, axe Y = vers l'extérieur de la surface).")]
            public Transform hand;
            [Tooltip("Où la main se pose au repos, dans l'espace local de l'araignée.")]
            public Vector3 restOffset;
            [Tooltip("0 ou 1 : les deux groupes de pattes avancent chacun leur tour.")]
            public int group;
            [Tooltip("-1 = côté gauche, +1 = côté droit.")]
            public float side = 1f;

            [NonSerialized] public Vector3 foot, footNormal;
            [NonSerialized] public Vector3 stepFrom, stepTo, stepFromNormal, stepToNormal;
            [NonSerialized] public float stepT;
            [NonSerialized] public bool stepping, planted, initialized;
        }

        [Header("Références")]
        [Tooltip("Pivot du corps (tête, abdomen, épaules) : poussé loin des murs.")]
        public Transform body;
        public Transform abdomen;
        public Transform jaw;
        public SpiderMonster monster;
        public Leg[] legs = Array.Empty<Leg>();

        [Header("Pattes")]
        public float upperLength = 0.7f;
        public float lowerLength = 0.85f;
        public float upperThickness = 0.09f;
        public float lowerThickness = 0.06f;
        [Tooltip("Rayon de la main : distance gardée entre la main et la surface.")]
        public float footRadius = 0.07f;
        [Tooltip("Distance au-delà de laquelle une patte fait un pas.")]
        public float stepDistance = 0.4f;
        public float stepDuration = 0.16f;
        public float stepHeight = 0.22f;
        [Tooltip("Les pattes anticipent le déplacement (en secondes).")]
        public float velocityLead = 0.12f;

        [Header("Corps")]
        [Tooltip("Distance minimale gardée entre le centre du corps et les murs.")]
        public float bodyRadius = 0.6f;
        [Tooltip("Le centre du corps est à cette distance sous le pivot.")]
        public float bodyCenterDrop = 0.4f;
        public float bodySmoothing = 10f;

        [Header("Mâchoire")]
        public float jawIdleAngle = 8f;
        public float jawChaseAngle = 22f;
        public float jawAttackAngle = 42f;

        float MaxReach => (upperLength + lowerLength) * 0.97f;

        readonly RaycastHit[] _hits = new RaycastHit[16];
        readonly Dictionary<Collider, bool> _validColliders = new();
        readonly bool[] _groupStepping = new bool[2];
        Vector3 _bodyRestLocal;
        Vector3 _abdomenRestScale = Vector3.one;
        Quaternion _jawRest = Quaternion.identity;
        float _jawAngle;
        Vector3 _lastPosition;
        Vector3 _velocity;

        // La fiche de Claude Design (Resources/Animations/Araignee_poses) : elle s'ajoute aux pattes automatiques.
        struct Posture
        {
            public Vector3 body, bodyPos, frontL, frontR;
            public float abdomen, jaw, curl;
        }
        PoseLibrary _sheet;
        string _clip;
        float _clipTime;
        SpiderState _shown = SpiderState.Patrouille;
        Posture _now = new() { abdomen = 1f, jaw = -1f };
        Quaternion _bodyRest = Quaternion.identity;
        int _frontL = -1, _frontR = -1;
        float _turn = 1f;

        void Awake()
        {
            if (body != null) { _bodyRestLocal = body.localPosition; _bodyRest = body.localRotation; }
            _sheet = PoseLibrary.Load("Araignee");
            FindFrontLegs();
            if (abdomen != null) _abdomenRestScale = abdomen.localScale;
            if (jaw != null) _jawRest = jaw.localRotation;
            _lastPosition = transform.position;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            var frameVelocity = (transform.position - _lastPosition) / dt;
            _lastPosition = transform.position;
            _velocity = Vector3.Lerp(_velocity, frameVelocity, 1f - Mathf.Exp(-10f * dt));

            UpdateSheet(dt);
            UpdateBody(dt);

            _groupStepping[0] = _groupStepping[1] = false;
            foreach (var leg in legs)
                if (leg.stepping) _groupStepping[leg.group & 1] = true;

            // Figée net quand elle repère quelqu'un : pas une patte ne bouge.
            if (_clip != "Repere" || _clipTime > 0.25f)
                foreach (var leg in legs) UpdateFoot(leg, dt);
            foreach (var leg in legs) PoseLeg(leg, true);

            UpdateFace(dt);
        }

        // ------------------------------------------------------------------
        // Fiche d'animation : longues immobilités, puis des gestes très rapides
        // ------------------------------------------------------------------

        void FindFrontLegs()
        {
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i].side < 0f) { if (_frontL < 0 || legs[i].restOffset.z > legs[_frontL].restOffset.z) _frontL = i; }
                else if (_frontR < 0 || legs[i].restOffset.z > legs[_frontR].restOffset.z) _frontR = i;
            }
        }

        static Posture Read(PoseLibrary.Clip clip, float time) => new()
        {
            body = clip.Vector3At("body", time), bodyPos = clip.Vector3At("bodyPos", time),
            frontL = clip.Vector3At("pattesAvantL", time), frontR = clip.Vector3At("pattesAvantR", time),
            abdomen = clip.At("abdomen", time, 1f), jaw = clip.At("jaw", time, -1f), curl = clip.At("pattesRepliees", time),
        };

        void UpdateSheet(float dt)
        {
            if (_sheet == null) return;
            var state = monster != null && monster.IsSpawned ? monster.State.Value : SpiderState.Patrouille;
            _clipTime += dt;
            if (state != _shown)
            {
                var previous = _shown;
                _shown = state;
                _clipTime = 0f;
                _clip = state switch
                {
                    SpiderState.Poursuite when previous == SpiderState.Patrouille => "Repere",
                    SpiderState.Attaque => "Chute",
                    SpiderState.Fuite => "Fuite",
                    _ => null,
                };
                _turn = Turn();
            }
            if (state == SpiderState.Attaque && monster.BiteTime >= 0f) { _clip = "Morsure"; _clipTime = 0.12f + monster.BiteTime; }
            else if (state == SpiderState.Attaque) { _clip = "Chute"; _clipTime = monster.Drop01 * 0.5f; }
            else if (state == SpiderState.Patrouille) { if (_clip != "Repos" && _velocity.magnitude < 0.2f) { _clip = "Repos"; _clipTime = 0f; } else if (_velocity.magnitude >= 0.2f) _clip = null; }

            var target = new Posture { abdomen = 1f, jaw = -1f };
            if (_clip != null && _sheet.clips.TryGetValue(_clip, out var clip))
            {
                if (clip.loop || _clipTime <= clip.duration) target = Read(clip, _clipTime);
                else _clip = null;
                if (_clip is "Repere" or "Fuite") { target.body.y *= _turn; target.bodyPos.x *= _turn; }
            }
            float k = 1f - Mathf.Exp(-(_clip != null && _clip != "Repos" ? 40f : 8f) * dt);
            _now.body = Vector3.Lerp(_now.body, target.body, k);
            _now.bodyPos = Vector3.Lerp(_now.bodyPos, target.bodyPos, k);
            _now.frontL = Vector3.Lerp(_now.frontL, target.frontL, k);
            _now.frontR = Vector3.Lerp(_now.frontR, target.frontR, k);
            _now.abdomen = Mathf.Lerp(_now.abdomen, target.abdomen, k);
            _now.curl = Mathf.Lerp(_now.curl, target.curl, k);
            _now.jaw = target.jaw;
        }

        /// <summary>De quel côté est le joueur le plus proche (la tête pivote vers lui).</summary>
        float Turn()
        {
            float best = float.MaxValue, side = 1f;
            foreach (var p in Player.PlayerNetwork.All.Values)
            {
                if (p == null || p.IsDead) continue;
                var local = transform.InverseTransformPoint(p.transform.position);
                local.y = 0f;
                if (local.sqrMagnitude < best) { best = local.sqrMagnitude; side = local.x < 0f ? -1f : 1f; }
            }
            return side;
        }

        /// <summary>Éditeur : une pose de la fiche (captures de contrôle, sans physique).</summary>
        public void Preview(string name, float time)
        {
            _sheet = PoseLibrary.Load("Araignee");
            if (_sheet == null || !_sheet.clips.TryGetValue(name, out var clip)) return;
            _frontL = _frontR = -1;
            FindFrontLegs();
            _now = Read(clip, time);
            if (body != null) { body.localRotation = Quaternion.Euler(_now.body); body.localPosition = _now.bodyPos; }
            if (jaw != null) jaw.localRotation = Quaternion.Euler(_now.jaw, 0f, 0f);
            SnapToRest();
        }

        /// <summary>Où va vraiment la main : patte avant qui tâte le vide, ou pattes repliées contre le corps.</summary>
        Vector3 HandTarget(Leg leg)
        {
            var foot = leg.foot;
            int index = leg == (_frontL >= 0 ? legs[_frontL] : null) ? -1 : leg == (_frontR >= 0 ? legs[_frontR] : null) ? 1 : 0;
            var v = index < 0 ? _now.frontL : index > 0 ? _now.frontR : Vector3.zero;
            if (v.sqrMagnitude > 0.01f)
            {
                // Elle est la tête en bas : « lever » la patte, pour elle, c'est la tendre vers le vide, sous le plafond.
                var turn = transform.rotation * Quaternion.Euler(-v.x, v.y, v.z) * Quaternion.Inverse(transform.rotation);
                foot = leg.shoulder.position + turn * (foot - leg.shoulder.position);
            }
            if (_now.curl > 0.01f)
            {
                var frame = body != null ? body.rotation : transform.rotation;
                var folded = leg.shoulder.position + frame * new Vector3(leg.side * 0.16f, -0.28f, 0.1f + leg.restOffset.z * 0.12f);
                foot = Vector3.Lerp(foot, folded, _now.curl);
            }
            return foot;
        }

        // ------------------------------------------------------------------
        // Corps : repoussé loin des murs, respiration
        // ------------------------------------------------------------------

        void UpdateBody(float dt)
        {
            if (body == null) return;

            Vector3 center = transform.position + Vector3.down * bodyCenterDrop;
            Vector3 push = Vector3.zero;
            for (int i = 0; i < 8; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                if (Cast(center, 0.05f, dir, bodyRadius, out var hit))
                    push -= dir * (bodyRadius - hit.distance);
            }
            push *= 0.6f; // les rayons en diagonale comptent en double
            push = Vector3.ClampMagnitude(push, bodyRadius);

            Vector3 target = _bodyRestLocal + transform.InverseTransformVector(push) + _now.bodyPos;
            body.localRotation = _bodyRest * Quaternion.Euler(_now.body);
            body.localPosition = Vector3.Lerp(body.localPosition, target, 1f - Mathf.Exp(-bodySmoothing * dt));

            if (abdomen != null)
            {
                float breath = _clip != null ? _now.abdomen : _now.abdomen + Mathf.Sin(Time.time * 2.2f) * 0.035f;
                abdomen.localScale = new Vector3(_abdomenRestScale.x * breath, _abdomenRestScale.y * breath, _abdomenRestScale.z);
            }
        }

        void UpdateFace(float dt)
        {
            if (jaw == null) return;
            float target = jawIdleAngle + Mathf.Sin(Time.time * 6f) * 3f;
            if (monster != null && monster.IsSpawned)
            {
                var state = monster.State.Value;
                if (state == SpiderState.Attaque) target = jawAttackAngle;
                else if (state == SpiderState.Poursuite) target = jawChaseAngle + Mathf.Sin(Time.time * 14f) * 6f;
            }
            if (_clip != null && _now.jaw >= 0f) target = _now.jaw;
            _jawAngle = Mathf.Lerp(_jawAngle, target, 1f - Mathf.Exp(-(_clip != null ? 40f : 12f) * dt));
            jaw.localRotation = _jawRest * Quaternion.Euler(_jawAngle, 0f, 0f);
        }

        // ------------------------------------------------------------------
        // Où poser chaque main
        // ------------------------------------------------------------------

        void UpdateFoot(Leg leg, float dt)
        {
            Vector3 shoulder = leg.shoulder.position;
            Vector3 lead = new Vector3(_velocity.x, 0f, _velocity.z) * velocityLead;
            Vector3 ideal = transform.TransformPoint(leg.restOffset) + Vector3.ClampMagnitude(lead, stepDistance);

            if (!FindFoothold(shoulder, ideal, out var pos, out var normal))
            {
                // Aucune surface à portée (l'araignée descend au bout de son fil) : la patte se recroqueville et gigote.
                Vector3 dangle = shoulder + transform.rotation * new Vector3(leg.side * 0.5f, -0.45f, leg.restOffset.z * 0.35f);
                dangle += transform.up * Mathf.Sin(Time.time * 11f + leg.restOffset.z * 7f + leg.side) * 0.12f;
                if (Cast(shoulder, footRadius, (dangle - shoulder).normalized, (dangle - shoulder).magnitude, out var wall))
                    dangle = shoulder + (dangle - shoulder).normalized * wall.distance; // pas à travers un mur non plus
                float k = 1f - Mathf.Exp(-14f * dt);
                leg.foot = leg.initialized ? Vector3.Lerp(leg.foot, dangle, k) : dangle;
                leg.footNormal = Vector3.Slerp(leg.initialized ? leg.footNormal : Vector3.down, (dangle - shoulder).normalized, k);
                leg.stepping = false;
                leg.planted = false;
                leg.initialized = true;
                return;
            }

            if (!leg.initialized)
            {
                leg.foot = pos;
                leg.footNormal = normal;
                leg.planted = true;
                leg.initialized = true;
                return;
            }

            if (leg.stepping)
            {
                // Pas en cours : la cible peut bouger pendant le pas.
                leg.stepTo = pos;
                leg.stepToNormal = normal;
                leg.stepT += dt / stepDuration;
                float t = Mathf.Clamp01(leg.stepT);
                float eased = t * t * (3f - 2f * t);
                Vector3 n = Vector3.Slerp(leg.stepFromNormal, leg.stepToNormal, eased).normalized;
                // La main se décolle toujours VERS la pièce (le long de la normale), jamais dans le mur.
                leg.foot = Vector3.Lerp(leg.stepFrom, leg.stepTo, eased) + n * (Mathf.Sin(t * Mathf.PI) * stepHeight);
                leg.footNormal = n;
                if (t >= 1f)
                {
                    leg.stepping = false;
                    leg.planted = true;
                }
                return;
            }

            bool tooFar = (leg.foot - pos).sqrMagnitude > stepDistance * stepDistance;
            bool overReached = (leg.foot - shoulder).magnitude > MaxReach;
            bool blocked = !leg.planted || PathBlocked(shoulder, leg.foot);
            bool otherGroupBusy = _groupStepping[(leg.group + 1) & 1];

            if ((tooFar && !otherGroupBusy) || overReached || blocked)
            {
                leg.stepFrom = leg.foot;
                leg.stepFromNormal = leg.footNormal;
                leg.stepTo = pos;
                leg.stepToNormal = normal;
                leg.stepT = 0f;
                leg.stepping = true;
                _groupStepping[leg.group & 1] = true;
            }
        }

        /// <summary>
        /// Cherche une prise pour la main : d'abord sur le trajet épaule → point idéal
        /// (si un mur est sur le chemin, la main se pose dessus), sinon au plafond au-dessus du point idéal.
        /// </summary>
        bool FindFoothold(Vector3 shoulder, Vector3 ideal, out Vector3 position, out Vector3 normal)
        {
            position = ideal;
            normal = Vector3.down;

            Vector3 toIdeal = ideal - shoulder;
            float distance = toIdeal.magnitude;
            if (distance < 0.001f) return false;
            Vector3 dir = toIdeal / distance;
            float reach = Mathf.Min(distance + 0.25f, MaxReach);

            if (Cast(shoulder, footRadius, dir, reach, out var hit))
            {
                position = shoulder + dir * hit.distance;
                normal = hit.normal;
                return true;
            }

            Vector3 probe = shoulder + dir * Mathf.Min(distance, MaxReach);
            if (Cast(probe + Vector3.down * 0.5f, footRadius * 0.5f, Vector3.up, 1.2f, out hit))
            {
                Vector3 candidate = hit.point + hit.normal * footRadius;
                if ((candidate - shoulder).magnitude <= MaxReach && !PathBlocked(shoulder, candidate))
                {
                    position = candidate;
                    normal = hit.normal;
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Pose de la patte (IK à deux segments)
        // ------------------------------------------------------------------

        /// <summary>Place les segments, le genou et la main. checkCollisions = false dans l'éditeur.</summary>
        void PoseLeg(Leg leg, bool checkCollisions)
        {
            Vector3 s = leg.shoulder.position;
            Vector3 toFoot = HandTarget(leg) - s;
            float a = upperLength, b = lowerLength;
            float d = Mathf.Clamp(toFoot.magnitude, Mathf.Abs(a - b) + 0.02f, a + b - 0.001f);
            Vector3 dir = toFoot.sqrMagnitude > 1e-6f ? toFoot.normalized : Vector3.down;
            Vector3 f = s + dir * d; // si la main est trop loin, elle est ramenée (la patte ne s'étire pas)

            Vector3 outward = s - (body != null ? body.position : transform.position);
            outward.y = 0f;
            outward = outward.sqrMagnitude > 1e-4f ? outward.normalized : transform.right * leg.side;

            // Le genou plie vers la pièce. On essaie plusieurs directions jusqu'à en trouver une libre.
            Vector3 knee = ComputeKnee(s, dir, d, a, b, outward + Vector3.down * 0.9f);
            if (checkCollisions && (PathBlocked(s, knee) || PathBlocked(knee, f)))
            {
                Vector3[] poles = { Vector3.down, -outward + Vector3.down, transform.forward + Vector3.down, -transform.forward + Vector3.down };
                foreach (var pole in poles)
                {
                    Vector3 candidate = ComputeKnee(s, dir, d, a, b, pole);
                    if (!PathBlocked(s, candidate) && !PathBlocked(candidate, f))
                    {
                        knee = candidate;
                        break;
                    }
                }
            }

            PlaceSegment(leg.upper, s, knee, upperThickness);
            PlaceSegment(leg.lower, knee, f, lowerThickness);
            if (leg.knee != null) leg.knee.position = knee;

            if (leg.hand != null)
            {
                Vector3 up = leg.footNormal.sqrMagnitude > 1e-4f ? leg.footNormal.normalized : -dir;
                Vector3 forward = Vector3.ProjectOnPlane(f - knee, up);
                if (forward.sqrMagnitude < 1e-4f) forward = Vector3.ProjectOnPlane(transform.forward, up);
                if (forward.sqrMagnitude < 1e-4f) forward = Vector3.ProjectOnPlane(transform.right, up);
                leg.hand.SetPositionAndRotation(f, Quaternion.LookRotation(forward.normalized, up));
            }
        }

        static Vector3 ComputeKnee(Vector3 shoulder, Vector3 dir, float d, float a, float b, Vector3 pole)
        {
            float along = (a * a - b * b + d * d) / (2f * d);
            float height = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 bend = Vector3.ProjectOnPlane(pole, dir);
            if (bend.sqrMagnitude < 1e-4f) bend = Vector3.ProjectOnPlane(Vector3.down, dir);
            if (bend.sqrMagnitude < 1e-4f) bend = Vector3.ProjectOnPlane(Vector3.forward, dir);
            return shoulder + dir * along + bend.normalized * height;
        }

        /// <summary>Oriente une capsule (axe Y, hauteur 2) entre deux points.</summary>
        static void PlaceSegment(Transform segment, Vector3 from, Vector3 to, float thickness)
        {
            if (segment == null) return;
            Vector3 d = to - from;
            float length = Mathf.Max(d.magnitude, 0.001f);
            segment.SetPositionAndRotation((from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, d / length));
            segment.localScale = new Vector3(thickness, length * 0.5f, thickness);
        }

        // ------------------------------------------------------------------
        // Physique : on ne s'accroche qu'au décor (pas aux joueurs, butins, chariot...)
        // ------------------------------------------------------------------

        bool PathBlocked(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float distance = d.magnitude;
            if (distance < 0.01f) return false;
            // On s'arrête un peu avant la main, qui est posée tout contre une surface.
            return Cast(from, 0.02f, d / distance, Mathf.Max(0f, distance - footRadius * 0.5f), out _);
        }

        bool Cast(Vector3 origin, float radius, Vector3 direction, float distance, out RaycastHit best)
        {
            best = default;
            int count = Physics.SphereCastNonAlloc(origin, radius, direction, _hits, distance, ~0, QueryTriggerInteraction.Ignore);
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var h = _hits[i];
                if (h.distance <= 0f && h.point == Vector3.zero) continue; // déjà à l'intérieur au départ
                if (h.distance >= bestDistance || !IsScenery(h.collider)) continue;
                best = h;
                bestDistance = h.distance;
            }
            return bestDistance < float.MaxValue;
        }

        bool IsScenery(Collider c)
        {
            if (_validColliders.TryGetValue(c, out bool valid)) return valid;
            valid = !(c is CharacterController)
                    && !c.transform.IsChildOf(transform)
                    && (c.attachedRigidbody == null || c.attachedRigidbody.isKinematic);
            _validColliders[c] = valid;
            return valid;
        }

        // ------------------------------------------------------------------
        // Éditeur : pose de repos (pour voir le modèle sans lancer le jeu)
        // ------------------------------------------------------------------

        /// <summary>Met chaque main à sa position de repos, sans physique. Utilisé par le constructeur du niveau.</summary>
        [ContextMenu("Pose de repos")]
        public void SnapToRest()
        {
            foreach (var leg in legs)
            {
                leg.foot = transform.TransformPoint(leg.restOffset);
                leg.footNormal = Vector3.down;
                PoseLeg(leg, false);
                leg.initialized = false;
            }
        }
    }
}
