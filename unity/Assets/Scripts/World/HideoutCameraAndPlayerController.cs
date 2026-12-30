using Realities.Unity.Duel;
using Realities.Unity.InputHandling;
using UnityEngine;
#if REALITIES_HAS_URP
using UnityEngine.Rendering.Universal;
#endif

namespace Realities.Unity.World
{
    public enum HideoutCameraMode
    {
        SeatedAtTable = 0,
        ExploringRoom = 1,
    }

    public sealed class HideoutCameraAndPlayerController : MonoBehaviour
    {
        private const float StandingEyeHeight = 1.62f;
        private const float WalkSpeed = 3.2f;
        private const float MouseSensitivity = 2.2f;
        private const float DaisLimit = 3.85f;
        private const float TableExclusionRadius = 1.58f;
        private const float TransitionDuration = 0.45f;

        private Camera _camera;
        private CharacterController _playerBody;
        private SecretHideoutBuilder _hideout;
        private DuelTableHud _hud;
        private HideoutCameraMode _mode = HideoutCameraMode.SeatedAtTable;

        private float _transitionTimer;
        private bool _isTransitioning;
        private Vector3 _transStartPos;
        private Quaternion _transStartRot;
        private Vector3 _transEndPos;
        private Quaternion _transEndRot;
        private HideoutCameraMode _pendingMode;

        private float _lookYaw;
        private float _lookPitch;
        private float _headBobTimer;
        private float _shakeIntensity;
        private float _shakeTimer;
        private bool _cursorLocked;
        private bool _modalWasOpenLastFrame;

        public HideoutCameraMode Mode
        {
            get { return _mode; }
        }

        public bool IsSeated
        {
            get { return _mode == HideoutCameraMode.SeatedAtTable; }
        }

        public bool IsTransitioning
        {
            get { return _isTransitioning; }
        }

        public bool IsLookingAtTable { get; private set; }

        public bool IsNearTable
        {
            get
            {
                if (_playerBody == null || _hideout == null)
                {
                    return true;
                }

                var flatPos = new Vector2(
                    _playerBody.transform.position.x,
                    _playerBody.transform.position.z
                );
                var tablePos = new Vector2(_hideout.TableCenter.x, _hideout.TableCenter.z);
                return Vector2.Distance(flatPos, tablePos) <= 2.65f;
            }
        }

        public Camera ActiveCamera
        {
            get { return _camera; }
        }

        public void SetHud(DuelTableHud hud)
        {
            _hud = hud;
        }

        public void Initialize(SecretHideoutBuilder hideout)
        {
            _hideout = hideout;
            _camera = Camera.main;
            if (_camera == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _camera = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            _camera.fieldOfView = 55f;
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = 85f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.024f, 0.035f, 0.068f);

#if REALITIES_HAS_URP
            var camData = _camera.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camData.stopNaN = true;
#endif

            var bodyGo = new GameObject("HideoutPlayerBody");
            bodyGo.transform.SetParent(transform, false);
            bodyGo.transform.position = _hideout.StandingSpawnPosition;
            _playerBody = bodyGo.AddComponent<CharacterController>();
            _playerBody.height = 1.72f;
            _playerBody.radius = 0.30f;
            _playerBody.center = new Vector3(0f, 0.86f, 0f);

            SnapToSeated();
        }

        public void StandUp()
        {
            if (_isTransitioning || _mode == HideoutCameraMode.ExploringRoom || _hideout == null)
            {
                return;
            }

            _playerBody.enabled = false;
            _playerBody.transform.position = _hideout.StandingSpawnPosition;
            _playerBody.enabled = true;

            _lookYaw = 0f;
            _lookPitch = 6f;

            var targetPos = _hideout.StandingSpawnPosition + new Vector3(0f, StandingEyeHeight, 0f);
            var targetRot = Quaternion.Euler(_lookPitch, _lookYaw, 0f);
            BeginTransition(targetPos, targetRot, HideoutCameraMode.ExploringRoom);
        }

        public void SitDown()
        {
            if (_isTransitioning || _mode == HideoutCameraMode.SeatedAtTable || _hideout == null)
            {
                return;
            }

            SetCursorLock(false);
            var targetRot = Quaternion.LookRotation(
                _hideout.SeatedCameraLookTarget - _hideout.SeatedCameraPosition,
                Vector3.up
            );
            BeginTransition(
                _hideout.SeatedCameraPosition,
                targetRot,
                HideoutCameraMode.SeatedAtTable
            );
        }

        public void TriggerCameraShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void Update()
        {
            if (_camera == null || _hideout == null)
            {
                return;
            }

            var shakeOffset = ComputeShakeOffset();

            if (_isTransitioning)
            {
                _transitionTimer += Time.deltaTime;
                var t = Mathf.Clamp01(_transitionTimer / TransitionDuration);
                var smooth = t * t * (3f - 2f * t);
                _camera.transform.position =
                    Vector3.Lerp(_transStartPos, _transEndPos, smooth) + shakeOffset;
                _camera.transform.rotation = Quaternion.Slerp(_transStartRot, _transEndRot, smooth);

                if (t >= 1f)
                {
                    _isTransitioning = false;
                    _mode = _pendingMode;
                    SetCursorLock(_mode == HideoutCameraMode.ExploringRoom);
                }

                return;
            }

            var modalOpen = _hud != null && _hud.IsModalOpen;
            var blockEscapeThisFrame = modalOpen || _modalWasOpenLastFrame;
            _modalWasOpenLastFrame = modalOpen;

            if (_mode == HideoutCameraMode.SeatedAtTable)
            {
                IsLookingAtTable = true;
                UpdateSeatedCamera(shakeOffset);
                if (!modalOpen && RealitiesInput.WasStandUpKeyPressed())
                {
                    StandUp();
                }
            }
            else
            {
                UpdateExplorationMovement(shakeOffset, modalOpen);
                if (!blockEscapeThisFrame && RealitiesInput.WasEscapePressed())
                {
                    SetCursorLock(!_cursorLocked);
                }

                if (
                    !modalOpen
                    && (
                        RealitiesInput.WasTabPressed()
                        || (RealitiesInput.WasSitKeyPressed() && IsNearTable)
                    )
                )
                {
                    SitDown();
                }
            }
        }

        private void UpdateSeatedCamera(Vector3 shakeOffset)
        {
            var mousePos = RealitiesInput.GetMousePosition();
            var nx = Mathf.Clamp((mousePos.x / Mathf.Max(1f, Screen.width)) * 2f - 1f, -1f, 1f);
            var ny = Mathf.Clamp((mousePos.y / Mathf.Max(1f, Screen.height)) * 2f - 1f, -1f, 1f);

            var baseRot = Quaternion.LookRotation(
                _hideout.SeatedCameraLookTarget - _hideout.SeatedCameraPosition,
                Vector3.up
            );
            var parallaxRot = baseRot * Quaternion.Euler(-ny * 5.5f, nx * 6.5f, 0f);
            var targetPos =
                _hideout.SeatedCameraPosition + new Vector3(nx * 0.04f, ny * 0.025f, 0f);

            _camera.transform.position =
                Vector3.Lerp(_camera.transform.position, targetPos, Time.deltaTime * 6f)
                + shakeOffset;
            _camera.transform.rotation = Quaternion.Slerp(
                _camera.transform.rotation,
                parallaxRot,
                Time.deltaTime * 6f
            );
        }

        private void UpdateExplorationMovement(Vector3 shakeOffset, bool modalOpen)
        {
            if (modalOpen)
            {
                if (_cursorLocked)
                {
                    SetCursorLock(false);
                }

                return;
            }

            var mousePos = RealitiesInput.GetMousePosition();
            var overUi = _hud != null && _hud.IsPointerOverUi(mousePos);

            if (!_cursorLocked && !overUi && RealitiesInput.WasLeftMousePressedThisFrame())
            {
                SetCursorLock(true);
            }

            if (_cursorLocked || RealitiesInput.IsRightMouseHeld())
            {
                var lookDelta = RealitiesInput.GetMouseLookDelta();
                _lookYaw += lookDelta.x * MouseSensitivity;
                _lookPitch = Mathf.Clamp(_lookPitch - lookDelta.y * MouseSensitivity, -65f, 70f);
            }

            var moveAxes = RealitiesInput.GetMoveAxes();
            var moveDir =
                Quaternion.Euler(0f, _lookYaw, 0f)
                * new Vector3(moveAxes.x, 0f, moveAxes.y).normalized;

            if (moveDir.sqrMagnitude > 0.01f)
            {
                _playerBody.Move(moveDir * WalkSpeed * Time.deltaTime);
                _headBobTimer += Time.deltaTime * 9.5f;
            }
            else
            {
                _headBobTimer = 0f;
            }

            // Keep player on the circular Vorton dais and outside the circular Toy Pad table.
            var clamped = _playerBody.transform.position;
            var radial = new Vector2(clamped.x, clamped.z);
            var dist = radial.magnitude;
            if (dist > DaisLimit)
            {
                radial = radial.normalized * DaisLimit;
            }
            else if (dist < TableExclusionRadius)
            {
                var dir = dist > 0.001f ? radial / dist : new Vector2(0f, -1f);
                radial = dir * TableExclusionRadius;
            }

            clamped.x = radial.x;
            clamped.z = radial.y;
            clamped.y = 0f;
            _playerBody.transform.position = clamped;

            var bobY = moveDir.sqrMagnitude > 0.01f ? Mathf.Sin(_headBobTimer) * 0.032f : 0f;
            _camera.transform.position =
                _playerBody.transform.position
                + new Vector3(0f, StandingEyeHeight + bobY, 0f)
                + shakeOffset;
            _camera.transform.rotation = Quaternion.Euler(_lookPitch, _lookYaw, 0f);

            var toTable = _hideout.TableCenter - _camera.transform.position;
            IsLookingAtTable =
                IsNearTable
                && toTable.sqrMagnitude > 0.01f
                && Vector3.Dot(_camera.transform.forward, toTable.normalized) > 0.72f;
        }

        private void BeginTransition(
            Vector3 endPos,
            Quaternion endRot,
            HideoutCameraMode targetMode
        )
        {
            _isTransitioning = true;
            _transitionTimer = 0f;
            _transStartPos = _camera.transform.position;
            _transStartRot = _camera.transform.rotation;
            _transEndPos = endPos;
            _transEndRot = endRot;
            _pendingMode = targetMode;
        }

        private void SnapToSeated()
        {
            _mode = HideoutCameraMode.SeatedAtTable;
            _camera.transform.position = _hideout.SeatedCameraPosition;
            _camera.transform.rotation = Quaternion.LookRotation(
                _hideout.SeatedCameraLookTarget - _hideout.SeatedCameraPosition,
                Vector3.up
            );
            SetCursorLock(false);
        }

        private void SetCursorLock(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private Vector3 ComputeShakeOffset()
        {
            if (_shakeTimer <= 0f)
            {
                _shakeIntensity = 0f;
                return Vector3.zero;
            }

            _shakeTimer -= Time.deltaTime;
            var strength = _shakeIntensity * Mathf.Clamp01(_shakeTimer * 4f);
            return new Vector3(
                Random.Range(-strength, strength),
                Random.Range(-strength, strength),
                Random.Range(-strength, strength) * 0.4f
            );
        }
    }
}
