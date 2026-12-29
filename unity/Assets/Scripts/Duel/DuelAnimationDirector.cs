using System.Collections;
using System.Collections.Generic;
using Realities.Unity.Visuals;
using Realities.Unity.World;
using UnityEngine;

namespace Realities.Unity.Duel
{
    public sealed class DuelAnimationDirector : MonoBehaviour
    {
        private HideoutCameraAndPlayerController _cameraController;

        public void Initialize(HideoutCameraAndPlayerController cameraController)
        {
            _cameraController = cameraController;
        }

        public void PlayDrawArc(
            Card3DView card,
            Vector3 deckPos,
            Vector3 handPos,
            Quaternion handRot
        )
        {
            if (card == null)
            {
                return;
            }

            StartCoroutine(DrawArcRoutine(card, deckPos, handPos, handRot));
        }

        public void PlayTributeSacrificeEffect(
            IReadOnlyList<Vector3> tributePositions,
            Vector3 targetPos,
            Color universeColor
        )
        {
            StartCoroutine(TributeRoutine(tributePositions, targetPos, universeColor));
        }

        public void PlaySummonSlamEffect(Vector3 tilePos, Color universeColor, bool isBoss)
        {
            StartCoroutine(SummonSlamRoutine(tilePos, universeColor, isBoss));
        }

        public void PlayTerrainMorphEffect(Vector3 tilePos, Color biomeColor)
        {
            StartCoroutine(TerrainMorphRoutine(tilePos, biomeColor));
        }

        public void PlayAttackSequence(
            Card3DView attacker,
            Vector3 targetPos,
            bool isDirect,
            bool attackerDestroyed
        )
        {
            if (attacker == null)
            {
                return;
            }

            StartCoroutine(AttackRoutine(attacker, targetPos, isDirect, attackerDestroyed));
        }

        private IEnumerator DrawArcRoutine(
            Card3DView card,
            Vector3 startPos,
            Vector3 endPos,
            Quaternion endRot
        )
        {
            card.SetAnimationLock(true);
            card.transform.position = startPos;
            var startRot = Quaternion.Euler(-90f, 0f, 0f);
            var duration = 0.34f;
            var elapsed = 0f;

            while (elapsed < duration && card != null)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var smooth = t * t * (3f - 2f * t);
                var pos = Vector3.Lerp(startPos, endPos, smooth);
                pos.y += Mathf.Sin(smooth * Mathf.PI) * 0.24f;
                card.transform.position = pos;
                card.transform.rotation = Quaternion.Slerp(startRot, endRot, smooth);
                yield return null;
            }

            if (card != null)
            {
                card.SetAnimationLock(false);
            }
        }

        private IEnumerator TributeRoutine(
            IReadOnlyList<Vector3> tributePositions,
            Vector3 targetPos,
            Color universeColor
        )
        {
            var rings = new List<GameObject>();
            var orbs = new List<GameObject>();
            var beamMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(1.0f, 0.72f, 0.18f),
                2.2f
            );
            var orbMat = BonelliMaterialFactory.CreateEmissiveMaterial(universeColor, 2.4f);

            for (var i = 0; i < tributePositions.Count; i++)
            {
                var ring = SpawnRing("TributeRing", tributePositions[i], 0.10f, beamMat);
                rings.Add(ring);
                var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name = "TributeOrb";
                orb.transform.position = tributePositions[i] + Vector3.up * 0.08f;
                orb.transform.localScale = Vector3.one * 0.09f;
                orb.GetComponent<Renderer>().material = orbMat;
                Object.Destroy(orb.GetComponent<Collider>());
                orbs.Add(orb);
            }

            var duration = 0.50f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                for (var i = 0; i < rings.Count; i++)
                {
                    if (rings[i] != null)
                    {
                        var p = tributePositions[i];
                        rings[i].transform.position = p + Vector3.up * (0.04f + t * 0.55f);
                        var s = Mathf.Lerp(0.16f, 0.34f, t);
                        rings[i].transform.localScale = new Vector3(s, 0.015f, s);
                    }

                    if (orbs[i] != null)
                    {
                        var start = tributePositions[i] + Vector3.up * 0.10f;
                        var dest = targetPos + Vector3.up * 0.25f;
                        var pos = Vector3.Lerp(start, dest, t * t);
                        pos.y += Mathf.Sin(t * Mathf.PI) * 0.22f;
                        orbs[i].transform.position = pos;
                    }
                }

                yield return null;
            }

            for (var i = 0; i < rings.Count; i++)
            {
                Object.Destroy(rings[i]);
            }

            for (var i = 0; i < orbs.Count; i++)
            {
                Object.Destroy(orbs[i]);
            }

            StartCoroutine(SummonSlamRoutine(targetPos, universeColor, true));
        }

        private IEnumerator SummonSlamRoutine(Vector3 tilePos, Color color, bool isBoss)
        {
            var mat = BonelliMaterialFactory.CreateEmissiveMaterial(color, isBoss ? 2.5f : 1.7f);
            var ring = SpawnRing("SummonShockwave", tilePos + Vector3.up * 0.02f, 0.12f, mat);
            var pillar = isBoss
                ? SpawnRing("BossBeam", tilePos + Vector3.up * 0.35f, 0.18f, mat)
                : null;

            if (_cameraController != null)
            {
                _cameraController.TriggerCameraShake(
                    isBoss ? 0.055f : 0.018f,
                    isBoss ? 0.26f : 0.12f
                );
            }

            var duration = isBoss ? 0.45f : 0.28f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var radius = Mathf.Lerp(0.14f, isBoss ? 0.68f : 0.42f, t);
                if (ring != null)
                {
                    ring.transform.localScale = new Vector3(
                        radius,
                        0.008f * (1f - t) + 0.002f,
                        radius
                    );
                }

                if (pillar != null)
                {
                    var pw = Mathf.Lerp(0.24f, 0.02f, t);
                    pillar.transform.localScale = new Vector3(pw, Mathf.Lerp(0.70f, 1.35f, t), pw);
                }

                yield return null;
            }

            if (ring != null)
            {
                Object.Destroy(ring);
            }

            if (pillar != null)
            {
                Object.Destroy(pillar);
            }
        }

        private IEnumerator TerrainMorphRoutine(Vector3 tilePos, Color biomeColor)
        {
            var mat = BonelliMaterialFactory.CreateEmissiveMaterial(biomeColor, 2.0f);
            var ring = SpawnRing("TerrainMorphRing", tilePos + Vector3.up * 0.03f, 0.18f, mat);
            var duration = 0.36f;
            var elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                if (ring != null)
                {
                    var s = Mathf.Lerp(0.20f, 0.48f, t);
                    ring.transform.position = tilePos + Vector3.up * (0.03f + t * 0.16f);
                    ring.transform.localScale = new Vector3(s, 0.012f, s);
                }

                yield return null;
            }

            if (ring != null)
            {
                Object.Destroy(ring);
            }
        }

        private IEnumerator AttackRoutine(
            Card3DView attacker,
            Vector3 targetPos,
            bool isDirect,
            bool attackerDestroyed
        )
        {
            var origin = attacker.transform.position;
            attacker.SetAnimationLock(true);

            // Rear back for anticipation.
            var windupPos = origin + Vector3.up * 0.14f - (targetPos - origin).normalized * 0.08f;
            yield return LerpPosition(attacker.transform, origin, windupPos, 0.12f);

            // Dynamic lunge across the table.
            var hitPoint =
                Vector3.Lerp(origin, targetPos, isDirect ? 0.72f : 0.85f) + Vector3.up * 0.10f;
            yield return LerpPosition(attacker.transform, windupPos, hitPoint, 0.13f);

            // Comic starburst impact & camera shake!
            var impactColor = isDirect
                ? new Color(1.0f, 0.32f, 0.18f)
                : new Color(1.0f, 0.88f, 0.24f);
            var burst = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            burst.name = "ImpactBurst";
            burst.transform.position = hitPoint;
            burst.transform.localScale = Vector3.one * 0.24f;
            burst.GetComponent<Renderer>().material = BonelliMaterialFactory.CreateEmissiveMaterial(
                impactColor,
                2.6f
            );
            Object.Destroy(burst.GetComponent<Collider>());

            if (_cameraController != null)
            {
                _cameraController.TriggerCameraShake(0.06f, 0.22f);
            }

            yield return new WaitForSeconds(0.11f);
            Object.Destroy(burst);

            if (!attackerDestroyed && attacker != null)
            {
                yield return LerpPosition(attacker.transform, hitPoint, origin, 0.18f);
                attacker.SetAnimationLock(false);
            }
            else if (attacker != null)
            {
                attacker.SetAnimationLock(false);
            }
        }

        private static IEnumerator LerpPosition(
            Transform target,
            Vector3 from,
            Vector3 to,
            float duration
        )
        {
            var elapsed = 0f;
            while (elapsed < duration && target != null)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                target.position = Vector3.Lerp(from, to, t * t);
                yield return null;
            }
        }

        private static GameObject SpawnRing(
            string name,
            Vector3 position,
            float scaleXZ,
            Material material
        )
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = new Vector3(scaleXZ, 0.01f, scaleXZ);
            go.GetComponent<Renderer>().material = material;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }
    }
}
