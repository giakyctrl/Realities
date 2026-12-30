using System;
using System.Collections;
using System.Collections.Generic;
using Realities.Unity.Visuals;
using Realities.Unity.World;
using UnityEngine;
using Object = UnityEngine.Object;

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

        public void PlayTransformAnimation(
            Card3DView card,
            Color energyColor,
            Action onMidpointSwap
        )
        {
            if (card == null)
            {
                if (onMidpointSwap != null)
                {
                    onMidpointSwap.Invoke();
                }

                return;
            }

            StartCoroutine(TransformRoutine(card, energyColor, onMidpointSwap));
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
            var crystals = new List<GameObject>();
            var beamMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(0.32f, 0.88f, 0.96f),
                2.0f
            );
            var crystalMat = BonelliMaterialFactory.CreateEmissiveMaterial(universeColor, 2.4f);
            var crystalMesh = ProceduralMeshBuilder.GetCrystalMesh(0.042f, 0.115f);

            for (var i = 0; i < tributePositions.Count; i++)
            {
                var ring = SpawnRing("CrystalChannelRing", tributePositions[i], 0.12f, beamMat);
                rings.Add(ring);

                var crystal = new GameObject("RealityCrystalOrb");
                crystal.transform.position = tributePositions[i] + Vector3.up * 0.10f;
                crystal.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
                crystal.AddComponent<MeshRenderer>().material = crystalMat;
                crystals.Add(crystal);
            }

            var duration = 0.54f;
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

                    if (crystals[i] != null)
                    {
                        var start = tributePositions[i] + Vector3.up * 0.12f;
                        var dest = targetPos + Vector3.up * 0.26f;
                        var pos = Vector3.Lerp(start, dest, t * t);
                        pos.y += Mathf.Sin(t * Mathf.PI) * 0.24f;
                        crystals[i].transform.position = pos;
                        crystals[i].transform.Rotate(0f, Time.deltaTime * 420f, 0f, Space.Self);
                    }
                }

                yield return null;
            }

            for (var i = 0; i < rings.Count; i++)
            {
                Object.Destroy(rings[i]);
            }

            for (var i = 0; i < crystals.Count; i++)
            {
                Object.Destroy(crystals[i]);
            }

            StartCoroutine(SummonSlamRoutine(targetPos, universeColor, true));
        }

        private IEnumerator TransformRoutine(
            Card3DView card,
            Color energyColor,
            Action onMidpointSwap
        )
        {
            card.SetAnimationLock(true);
            var originPos = card.transform.position;
            var originRot = card.transform.rotation;

            var ringMat = BonelliMaterialFactory.CreateEmissiveMaterial(energyColor, 2.5f);
            var ring = SpawnRing("TransformRing", originPos + Vector3.up * 0.05f, 0.18f, ringMat);
            var crystalMesh = ProceduralMeshBuilder.GetCrystalMesh(0.025f, 0.08f);
            var shards = new List<GameObject>();
            for (var i = 0; i < 4; i++)
            {
                var shard = new GameObject("TransformShard_" + i);
                shard.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
                shard.AddComponent<MeshRenderer>().material = ringMat;
                shards.Add(shard);
            }

            if (_cameraController != null)
            {
                _cameraController.TriggerCameraShake(0.035f, 0.22f);
            }

            var duration = 0.56f;
            var elapsed = 0f;
            var swapped = false;

            while (elapsed < duration && card != null)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var lift = Mathf.Sin(t * Mathf.PI) * 0.22f;
                card.transform.position = originPos + Vector3.up * lift;
                card.transform.rotation = originRot * Quaternion.Euler(0f, t * 360f, 0f);

                if (!swapped && t >= 0.5f)
                {
                    swapped = true;
                    if (onMidpointSwap != null)
                    {
                        onMidpointSwap.Invoke();
                    }
                }

                if (ring != null)
                {
                    var rs = Mathf.Lerp(0.18f, 0.58f, t);
                    ring.transform.position = originPos + Vector3.up * (0.04f + t * 0.34f);
                    ring.transform.localScale = new Vector3(rs, 0.014f, rs);
                }

                for (var i = 0; i < shards.Count; i++)
                {
                    if (shards[i] != null)
                    {
                        var ang = t * Mathf.PI * 3.5f + i * (Mathf.PI * 0.5f);
                        var rad = Mathf.Lerp(0.10f, 0.24f, Mathf.Sin(t * Mathf.PI));
                        shards[i].transform.position =
                            originPos
                            + new Vector3(Mathf.Cos(ang) * rad, lift + 0.06f, Mathf.Sin(ang) * rad);
                        shards[i].transform.Rotate(0f, Time.deltaTime * 360f, 0f, Space.Self);
                    }
                }

                yield return null;
            }

            if (!swapped && onMidpointSwap != null)
            {
                onMidpointSwap.Invoke();
            }

            if (card != null)
            {
                card.transform.position = originPos;
                card.transform.rotation = originRot;
                card.SetAnimationLock(false);
            }

            if (ring != null)
            {
                Object.Destroy(ring);
            }

            for (var i = 0; i < shards.Count; i++)
            {
                if (shards[i] != null)
                {
                    Object.Destroy(shards[i]);
                }
            }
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

            var windupPos = origin + Vector3.up * 0.14f - (targetPos - origin).normalized * 0.08f;
            yield return LerpPosition(attacker.transform, origin, windupPos, 0.12f);

            var hitPoint =
                Vector3.Lerp(origin, targetPos, isDirect ? 0.72f : 0.85f) + Vector3.up * 0.10f;
            yield return LerpPosition(attacker.transform, windupPos, hitPoint, 0.13f);

            var impactColor = isDirect
                ? new Color(0.88f, 0.24f, 0.22f)
                : new Color(0.32f, 0.88f, 0.96f);
            var burst = new GameObject("ImpactCrystalBurst");
            burst.transform.position = hitPoint;
            burst.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshBuilder.GetCrystalMesh(
                0.13f,
                0.24f
            );
            burst.AddComponent<MeshRenderer>().material =
                BonelliMaterialFactory.CreateEmissiveMaterial(impactColor, 2.3f);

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
