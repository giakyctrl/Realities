using System;
using System.Collections;
using System.Collections.Generic;
using Realities.Unity.Visuals;
using Realities.Unity.World;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Realities.Unity.Duel
{
    public sealed class DuelAnimationDirector : MonoBehaviour
    {
        private static readonly WaitForSeconds ImpactPauseWait = new WaitForSeconds(0.11f);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private static readonly Vector3 TributeCrystalScale = Vector3.one;
        private static readonly Vector3 TransformShardScale = new Vector3(
            0.025f / 0.042f,
            0.08f / 0.115f,
            0.025f / 0.042f
        );
        private static readonly Vector3 ImpactBurstScale = new Vector3(
            0.13f / 0.042f,
            0.24f / 0.115f,
            0.13f / 0.042f
        );

        private HideoutCameraAndPlayerController _cameraController;
        private MaterialPropertyBlock _mpb;
        private readonly Stack<GameObject> _ringPool = new Stack<GameObject>();
        private readonly Stack<GameObject> _crystalPool = new Stack<GameObject>();
        private readonly Dictionary<GameObject, Renderer> _rendererCache =
            new Dictionary<GameObject, Renderer>();

        public void Initialize(HideoutCameraAndPlayerController cameraController)
        {
            _cameraController = cameraController;
            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }
        }

        private void OnDestroy()
        {
            while (_ringPool.Count > 0)
            {
                var go = _ringPool.Pop();
                if (go != null)
                {
                    Object.Destroy(go);
                }
            }

            while (_crystalPool.Count > 0)
            {
                var go = _crystalPool.Pop();
                if (go != null)
                {
                    Object.Destroy(go);
                }
            }

            _rendererCache.Clear();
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
            var rings = new List<GameObject>(tributePositions.Count);
            var crystals = new List<GameObject>(tributePositions.Count);
            var beamHdr = ToHdrColor(new Color(0.32f, 0.88f, 0.96f), 2.0f);
            var crystalHdr = ToHdrColor(universeColor, 2.4f);

            for (var i = 0; i < tributePositions.Count; i++)
            {
                rings.Add(RentRing("CrystalChannelRing", tributePositions[i], 0.12f, beamHdr));
                crystals.Add(
                    RentCrystal(
                        "RealityCrystalOrb",
                        tributePositions[i] + Vector3.up * 0.10f,
                        TributeCrystalScale,
                        crystalHdr
                    )
                );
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
                ReturnRing(rings[i]);
            }

            for (var i = 0; i < crystals.Count; i++)
            {
                ReturnCrystal(crystals[i]);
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

            var ringHdr = ToHdrColor(energyColor, 2.5f);
            var ring = RentRing("TransformRing", originPos + Vector3.up * 0.05f, 0.18f, ringHdr);
            var shards = new List<GameObject>(4);
            for (var i = 0; i < 4; i++)
            {
                shards.Add(
                    RentCrystal("TransformShard_" + i, originPos, TransformShardScale, ringHdr)
                );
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

            ReturnRing(ring);
            for (var i = 0; i < shards.Count; i++)
            {
                ReturnCrystal(shards[i]);
            }
        }

        private IEnumerator SummonSlamRoutine(Vector3 tilePos, Color color, bool isBoss)
        {
            var hdr = ToHdrColor(color, isBoss ? 2.5f : 1.7f);
            var ring = RentRing("SummonShockwave", tilePos + Vector3.up * 0.02f, 0.12f, hdr);
            var pillar = isBoss
                ? RentRing("BossBeam", tilePos + Vector3.up * 0.35f, 0.18f, hdr)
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

            ReturnRing(ring);
            ReturnRing(pillar);
        }

        private IEnumerator TerrainMorphRoutine(Vector3 tilePos, Color biomeColor)
        {
            var hdr = ToHdrColor(biomeColor, 2.0f);
            var ring = RentRing("TerrainMorphRing", tilePos + Vector3.up * 0.03f, 0.18f, hdr);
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

            ReturnRing(ring);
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
            var burst = RentCrystal(
                "ImpactCrystalBurst",
                hitPoint,
                ImpactBurstScale,
                ToHdrColor(impactColor, 2.3f)
            );

            if (_cameraController != null)
            {
                _cameraController.TriggerCameraShake(0.06f, 0.22f);
            }

            yield return ImpactPauseWait;
            ReturnCrystal(burst);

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

        private GameObject RentRing(string name, Vector3 position, float scaleXZ, Color hdrColor)
        {
            GameObject go = null;
            while (_ringPool.Count > 0 && go == null)
            {
                go = _ringPool.Pop();
            }

            if (go == null)
            {
                go = CreateVfxObject(name, ProceduralMeshBuilder.GetVfxCylinderRingMesh());
            }

            go.name = name;
            go.transform.position = position;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = new Vector3(scaleXZ, 0.01f, scaleXZ);
            ApplyColor(go, hdrColor);
            go.SetActive(true);
            return go;
        }

        private GameObject RentCrystal(string name, Vector3 position, Vector3 scale, Color hdrColor)
        {
            GameObject go = null;
            while (_crystalPool.Count > 0 && go == null)
            {
                go = _crystalPool.Pop();
            }

            if (go == null)
            {
                go = CreateVfxObject(name, ProceduralMeshBuilder.GetCrystalMesh(0.042f, 0.115f));
            }

            go.name = name;
            go.transform.position = position;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = scale;
            ApplyColor(go, hdrColor);
            go.SetActive(true);
            return go;
        }

        private GameObject CreateVfxObject(string name, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = BonelliMaterialFactory.GetSharedVfxUnlitMaterial();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _rendererCache[go] = mr;
            return go;
        }

        private void ApplyColor(GameObject go, Color hdrColor)
        {
            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            if (_rendererCache.TryGetValue(go, out var mr) && mr != null)
            {
                _mpb.SetColor(BaseColorId, hdrColor);
                mr.SetPropertyBlock(_mpb);
            }
        }

        private void ReturnRing(GameObject go)
        {
            if (go == null)
            {
                return;
            }

            go.SetActive(false);
            _ringPool.Push(go);
        }

        private void ReturnCrystal(GameObject go)
        {
            if (go == null)
            {
                return;
            }

            go.SetActive(false);
            _crystalPool.Push(go);
        }

        private static Color ToHdrColor(Color color, float intensity)
        {
            var hdr = color * intensity;
            hdr.a = color.a;
            return hdr;
        }
    }
}
