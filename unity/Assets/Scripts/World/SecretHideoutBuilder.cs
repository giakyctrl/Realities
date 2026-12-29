using Realities.Unity.Visuals;
using UnityEngine;

namespace Realities.Unity.World
{
    public sealed class TableBellInteractable : MonoBehaviour { }

    public sealed class OpponentIdleMotion : MonoBehaviour
    {
        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot;

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
        }

        private void Update()
        {
            var t = Time.time;
            transform.localPosition =
                _baseLocalPos + new Vector3(0f, Mathf.Sin(t * 1.4f) * 0.015f, 0f);
            transform.localRotation =
                _baseLocalRot
                * Quaternion.Euler(Mathf.Sin(t * 0.8f) * 2.2f, Mathf.Sin(t * 0.55f) * 4f, 0f);
        }
    }

    public sealed class SecretHideoutBuilder : MonoBehaviour
    {
        public const float TableSurfaceY = 0.78f;

        public Vector3 TableCenter { get; private set; }
        public Vector3 SeatedCameraPosition { get; private set; }
        public Vector3 SeatedCameraLookTarget { get; private set; }
        public Vector3 StandingSpawnPosition { get; private set; }
        public GameObject BellObject { get; private set; }
        public Transform OpponentHeadTransform { get; private set; }

        public void BuildHideoutIfNeeded()
        {
            if (transform.Find("HideoutRoomRoot") != null)
            {
                return;
            }

            TableCenter = new Vector3(0f, TableSurfaceY, 0f);
            SeatedCameraPosition = new Vector3(0f, 1.56f, -1.24f);
            SeatedCameraLookTarget = new Vector3(0f, 0.82f, 0.06f);
            StandingSpawnPosition = new Vector3(0f, 0f, -2.05f);

            var root = new GameObject("HideoutRoomRoot").transform;
            root.SetParent(transform, false);

            ConfigureAtmosphere();
            BuildRoomShell(root);
            BuildDuelTable(root);
            BuildOpponentSilhouette(root);
            BuildPendantLamp(root);
            BuildRoomProps(root);
        }

        private void ConfigureAtmosphere()
        {
            var existingLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (var i = 0; i < existingLights.Length; i++)
            {
                if (existingLights[i].type == LightType.Directional)
                {
                    existingLights[i].intensity = 0.14f;
                    existingLights[i].color = new Color(0.50f, 0.56f, 0.72f);
                }
            }

            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.23f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.05f, 0.08f);
            RenderSettings.fogDensity = 0.065f;

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.04f, 0.04f, 0.07f);
            }
        }

        private void BuildRoomShell(Transform parent)
        {
            var floorMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.20f, 0.14f, 0.10f),
                0f,
                0.35f
            );
            var wallMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.26f, 0.22f, 0.20f),
                0f,
                0.32f
            );
            var wainscotMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.15f, 0.11f, 0.09f),
                0f,
                0.30f
            );
            var ceilingMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.14f, 0.12f, 0.12f),
                0f,
                0.40f
            );

            // 8m x 8m x 3.6m enclosed secret hideout.
            CreateBox(
                "Floor",
                parent,
                new Vector3(0f, -0.05f, 0f),
                new Vector3(8.2f, 0.1f, 8.2f),
                floorMat,
                true
            );
            CreateBox(
                "Ceiling",
                parent,
                new Vector3(0f, 3.65f, 0f),
                new Vector3(8.2f, 0.1f, 8.2f),
                ceilingMat,
                false
            );

            CreateBox(
                "WallNorth",
                parent,
                new Vector3(0f, 1.8f, 4.05f),
                new Vector3(8.2f, 3.6f, 0.1f),
                wallMat,
                true
            );
            CreateBox(
                "WallSouth",
                parent,
                new Vector3(0f, 1.8f, -4.05f),
                new Vector3(8.2f, 3.6f, 0.1f),
                wallMat,
                true
            );
            CreateBox(
                "WallEast",
                parent,
                new Vector3(4.05f, 1.8f, 0f),
                new Vector3(0.1f, 3.6f, 8.2f),
                wallMat,
                true
            );
            CreateBox(
                "WallWest",
                parent,
                new Vector3(-4.05f, 1.8f, 0f),
                new Vector3(0.1f, 3.6f, 8.2f),
                wallMat,
                true
            );

            // Wooden lower wainscoting panels for rich chiaroscuro contrast.
            CreateBox(
                "WainscotNorth",
                parent,
                new Vector3(0f, 0.55f, 3.97f),
                new Vector3(7.9f, 1.1f, 0.06f),
                wainscotMat,
                false
            );
            CreateBox(
                "WainscotSouth",
                parent,
                new Vector3(0f, 0.55f, -3.97f),
                new Vector3(7.9f, 1.1f, 0.06f),
                wainscotMat,
                false
            );
            CreateBox(
                "WainscotEast",
                parent,
                new Vector3(3.97f, 0.55f, 0f),
                new Vector3(0.06f, 1.1f, 7.9f),
                wainscotMat,
                false
            );
            CreateBox(
                "WainscotWest",
                parent,
                new Vector3(-3.97f, 0.55f, 0f),
                new Vector3(0.06f, 1.1f, 7.9f),
                wainscotMat,
                false
            );

            // Ceiling beams.
            for (var z = -2.4f; z <= 2.41f; z += 2.4f)
            {
                CreateBox(
                    "Rafter_" + z,
                    parent,
                    new Vector3(0f, 3.45f, z),
                    new Vector3(8f, 0.22f, 0.24f),
                    wainscotMat,
                    false
                );
            }
        }

        private void BuildDuelTable(Transform parent)
        {
            var woodMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.28f, 0.17f, 0.11f),
                0.008f,
                0.28f
            );
            var playmatMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.12f, 0.15f, 0.18f),
                0.005f,
                0.22f
            );
            var chairMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.22f, 0.14f, 0.09f),
                0.007f,
                0.25f
            );

            // Table top surface sits cleanly at Y = TableSurfaceY (0.78m).
            CreateBox(
                "TableTop",
                parent,
                new Vector3(0f, TableSurfaceY - 0.04f, 0f),
                new Vector3(2.15f, 0.08f, 1.48f),
                woodMat,
                true
            );
            CreateBox(
                "TablePlaymat",
                parent,
                new Vector3(0f, TableSurfaceY + 0.004f, 0f),
                new Vector3(1.92f, 0.008f, 1.24f),
                playmatMat,
                false
            );

            // Table legs.
            float[] lx = { -0.92f, 0.92f };
            float[] lz = { -0.58f, 0.58f };
            for (var ix = 0; ix < lx.Length; ix++)
            {
                for (var iz = 0; iz < lz.Length; iz++)
                {
                    CreateBox(
                        "TableLeg_" + ix + "_" + iz,
                        parent,
                        new Vector3(lx[ix], 0.37f, lz[iz]),
                        new Vector3(0.11f, 0.74f, 0.11f),
                        woodMat,
                        true
                    );
                }
            }

            // Player and opponent chairs.
            CreateBox(
                "PlayerChairSeat",
                parent,
                new Vector3(0f, 0.44f, -1.16f),
                new Vector3(0.56f, 0.06f, 0.52f),
                chairMat,
                true
            );
            CreateBox(
                "PlayerChairBack",
                parent,
                new Vector3(0f, 0.78f, -1.40f),
                new Vector3(0.56f, 0.64f, 0.06f),
                chairMat,
                true
            );
            CreateBox(
                "OppChairSeat",
                parent,
                new Vector3(0f, 0.44f, 1.16f),
                new Vector3(0.56f, 0.06f, 0.52f),
                chairMat,
                true
            );
            CreateBox(
                "OppChairBack",
                parent,
                new Vector3(0f, 0.78f, 1.40f),
                new Vector3(0.56f, 0.64f, 0.06f),
                chairMat,
                true
            );

            // Inscryption-style 3D brass turn bell on right side of the table.
            var bellMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.88f, 0.68f, 0.22f),
                0.006f,
                0.15f,
                new Color(0.14f, 0.10f, 0.02f)
            );
            var bellRoot = new GameObject("TurnBell");
            bellRoot.transform.SetParent(parent, false);
            bellRoot.transform.position = new Vector3(0.92f, TableSurfaceY + 0.01f, -0.10f);
            bellRoot.AddComponent<TableBellInteractable>();

            var baseDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseDisc.name = "BellBase";
            baseDisc.transform.SetParent(bellRoot.transform, false);
            baseDisc.transform.localScale = new Vector3(0.13f, 0.018f, 0.13f);
            baseDisc.GetComponent<Renderer>().material = BonelliMaterialFactory.CreateInkedMaterial(
                BonelliMaterialFactory.InkBlack,
                0.004f,
                0.1f
            );

            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "BellDome";
            dome.transform.SetParent(bellRoot.transform, false);
            dome.transform.localPosition = new Vector3(0f, 0.042f, 0f);
            dome.transform.localScale = new Vector3(0.10f, 0.075f, 0.10f);
            dome.GetComponent<Renderer>().material = bellMat;

            var hitCol = bellRoot.AddComponent<BoxCollider>();
            hitCol.center = new Vector3(0f, 0.05f, 0f);
            hitCol.size = new Vector3(0.18f, 0.14f, 0.18f);

            BellObject = bellRoot;
        }

        private void BuildOpponentSilhouette(Transform parent)
        {
            var cloakMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.08f, 0.08f, 0.11f),
                0.012f,
                0.35f
            );
            var eyeMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(1.0f, 0.72f, 0.28f),
                2.0f
            );

            var oppRoot = new GameObject("OpponentSilhouette");
            oppRoot.transform.SetParent(parent, false);
            oppRoot.transform.position = new Vector3(0f, 0.85f, 1.18f);

            var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.name = "OpponentTorso";
            torso.transform.SetParent(oppRoot.transform, false);
            torso.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            torso.transform.localScale = new Vector3(0.56f, 0.42f, 0.34f);
            torso.GetComponent<Renderer>().material = cloakMat;
            Object.Destroy(torso.GetComponent<Collider>());

            var headPivot = new GameObject("OpponentHead");
            headPivot.transform.SetParent(oppRoot.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.56f, -0.02f);
            headPivot.AddComponent<OpponentIdleMotion>();

            var hood = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hood.name = "OpponentHood";
            hood.transform.SetParent(headPivot.transform, false);
            hood.transform.localScale = new Vector3(0.32f, 0.36f, 0.32f);
            hood.GetComponent<Renderer>().material = cloakMat;
            Object.Destroy(hood.GetComponent<Collider>());

            var leftEye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leftEye.name = "LeftEye";
            leftEye.transform.SetParent(headPivot.transform, false);
            leftEye.transform.localPosition = new Vector3(-0.06f, 0.01f, -0.14f);
            leftEye.transform.localScale = new Vector3(0.036f, 0.022f, 0.022f);
            leftEye.GetComponent<Renderer>().material = eyeMat;
            Object.Destroy(leftEye.GetComponent<Collider>());

            var rightEye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rightEye.name = "RightEye";
            rightEye.transform.SetParent(headPivot.transform, false);
            rightEye.transform.localPosition = new Vector3(0.06f, 0.01f, -0.14f);
            rightEye.transform.localScale = new Vector3(0.036f, 0.022f, 0.022f);
            rightEye.GetComponent<Renderer>().material = eyeMat;
            Object.Destroy(rightEye.GetComponent<Collider>());

            OpponentHeadTransform = headPivot.transform;
        }

        private void BuildPendantLamp(Transform parent)
        {
            var cordMat = BonelliMaterialFactory.CreateInkedMaterial(
                BonelliMaterialFactory.InkBlack,
                0f,
                0f
            );
            var shadeMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.16f, 0.22f, 0.19f),
                0.008f,
                0.2f
            );
            var bulbMat = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(1.0f, 0.85f, 0.56f),
                2.2f
            );

            CreateBox(
                "LampCord",
                parent,
                new Vector3(0f, 2.95f, 0f),
                new Vector3(0.025f, 1.3f, 0.025f),
                cordMat,
                false
            );

            var shade = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shade.name = "LampShade";
            shade.transform.SetParent(parent, false);
            shade.transform.position = new Vector3(0f, 2.28f, 0f);
            shade.transform.localScale = new Vector3(0.46f, 0.10f, 0.46f);
            shade.GetComponent<Renderer>().material = shadeMat;
            Object.Destroy(shade.GetComponent<Collider>());

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "LampBulb";
            bulb.transform.SetParent(parent, false);
            bulb.transform.position = new Vector3(0f, 2.18f, 0f);
            bulb.transform.localScale = new Vector3(0.12f, 0.12f, 0.12f);
            bulb.GetComponent<Renderer>().material = bulbMat;
            Object.Destroy(bulb.GetComponent<Collider>());

            var lightGo = new GameObject("TablePendantLight");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.position = new Vector3(0f, 2.08f, 0f);
            var pointLight = lightGo.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.0f, 0.78f, 0.48f);
            pointLight.range = 10f;
            pointLight.intensity = 5.2f;
            pointLight.shadows = LightShadows.Soft;
        }

        private void BuildRoomProps(Transform parent)
        {
            var woodMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.24f, 0.16f, 0.10f),
                0.008f,
                0.28f
            );
            var crateMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.32f, 0.23f, 0.14f),
                0.008f,
                0.30f
            );
            var corkMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.56f, 0.40f, 0.24f),
                0.008f,
                0.20f
            );
            var doorMat = BonelliMaterialFactory.CreateInkedMaterial(
                new Color(0.18f, 0.12f, 0.08f),
                0.010f,
                0.35f
            );

            // Tall bookshelf filled with colorful comic/lore volumes (back-left).
            var shelfPos = new Vector3(-2.8f, 1.15f, 3.65f);
            CreateBox(
                "BookshelfFrame",
                parent,
                shelfPos,
                new Vector3(1.55f, 2.3f, 0.48f),
                woodMat,
                true
            );
            Color[] bookColors =
            {
                new Color(0.84f, 0.28f, 0.24f),
                new Color(0.24f, 0.48f, 0.86f),
                new Color(0.92f, 0.72f, 0.20f),
                new Color(0.30f, 0.62f, 0.42f),
            };
            for (var row = 0; row < 3; row++)
            {
                for (var b = 0; b < 5; b++)
                {
                    var bookMat = BonelliMaterialFactory.CreateInkedMaterial(
                        bookColors[(row + b) % bookColors.Length],
                        0.004f,
                        0.15f
                    );
                    CreateBox(
                        "Book_" + row + "_" + b,
                        parent,
                        new Vector3(-3.32f + b * 0.25f, 0.62f + row * 0.62f, 3.44f),
                        new Vector3(0.14f, 0.36f, 0.22f),
                        bookMat,
                        false
                    );
                }
            }

            // Wooden crates & workbench lantern (back-right).
            CreateBox(
                "CrateLarge",
                parent,
                new Vector3(3.15f, 0.42f, 2.95f),
                new Vector3(0.85f, 0.84f, 0.85f),
                crateMat,
                true
            );
            CreateBox(
                "CrateSmall",
                parent,
                new Vector3(2.95f, 1.09f, 3.05f),
                new Vector3(0.52f, 0.50f, 0.52f),
                crateMat,
                true
            );

            var lantern = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lantern.name = "MultiverseLantern";
            lantern.transform.SetParent(parent, false);
            lantern.transform.position = new Vector3(3.25f, 0.98f, 2.65f);
            lantern.transform.localScale = new Vector3(0.14f, 0.16f, 0.14f);
            lantern.GetComponent<Renderer>().material =
                BonelliMaterialFactory.CreateEmissiveMaterial(new Color(0.32f, 0.78f, 1.0f), 1.8f);
            Object.Destroy(lantern.GetComponent<Collider>());

            var lanternLightGo = new GameObject("LanternLight");
            lanternLightGo.transform.SetParent(parent, false);
            lanternLightGo.transform.position = new Vector3(3.25f, 1.08f, 2.65f);
            var lanternLight = lanternLightGo.AddComponent<Light>();
            lanternLight.type = LightType.Point;
            lanternLight.color = new Color(0.45f, 0.78f, 1.0f);
            lanternLight.range = 4.5f;
            lanternLight.intensity = 1.6f;

            // Secret evidence corkboard on East wall.
            CreateBox(
                "CorkboardFrame",
                parent,
                new Vector3(3.92f, 1.72f, 0.0f),
                new Vector3(0.08f, 1.25f, 1.95f),
                woodMat,
                false
            );
            CreateBox(
                "CorkboardSurface",
                parent,
                new Vector3(3.87f, 1.72f, 0.0f),
                new Vector3(0.04f, 1.10f, 1.80f),
                corkMat,
                false
            );
            var noteMat = BonelliMaterialFactory.CreateInkedMaterial(
                BonelliMaterialFactory.ComicPaperCream,
                0.003f,
                0.05f
            );
            CreateBox(
                "PinnedNote1",
                parent,
                new Vector3(3.83f, 1.90f, -0.45f),
                new Vector3(0.02f, 0.28f, 0.24f),
                noteMat,
                false
            );
            CreateBox(
                "PinnedNote2",
                parent,
                new Vector3(3.83f, 1.56f, 0.10f),
                new Vector3(0.02f, 0.28f, 0.30f),
                noteMat,
                false
            );
            CreateBox(
                "PinnedNote3",
                parent,
                new Vector3(3.83f, 1.84f, 0.52f),
                new Vector3(0.02f, 0.24f, 0.22f),
                noteMat,
                false
            );

            // Shuttered cool moonlight window on West wall.
            var windowGlow = BonelliMaterialFactory.CreateEmissiveMaterial(
                new Color(0.32f, 0.46f, 0.78f),
                1.0f
            );
            CreateBox(
                "MoonWindowFrame",
                parent,
                new Vector3(-3.94f, 2.25f, 0.2f),
                new Vector3(0.08f, 1.10f, 1.35f),
                woodMat,
                false
            );
            CreateBox(
                "MoonWindowPane",
                parent,
                new Vector3(-3.91f, 2.25f, 0.2f),
                new Vector3(0.04f, 0.94f, 1.18f),
                windowGlow,
                false
            );

            var moonLightGo = new GameObject("MoonlightBounce");
            moonLightGo.transform.SetParent(parent, false);
            moonLightGo.transform.position = new Vector3(-3.4f, 2.2f, 0.2f);
            var moonLight = moonLightGo.AddComponent<Light>();
            moonLight.type = LightType.Point;
            moonLight.color = new Color(0.46f, 0.64f, 1.0f);
            moonLight.range = 6.5f;
            moonLight.intensity = 1.8f;

            // Heavy iron-bound hideout door on North wall.
            CreateBox(
                "HideoutDoor",
                parent,
                new Vector3(0.95f, 1.15f, 3.92f),
                new Vector3(1.15f, 2.30f, 0.10f),
                doorMat,
                true
            );
            CreateBox(
                "DoorHandle",
                parent,
                new Vector3(0.55f, 1.08f, 3.83f),
                new Vector3(0.08f, 0.08f, 0.10f),
                crateMat,
                false
            );
        }

        private static GameObject CreateBox(
            string name,
            Transform parent,
            Vector3 position,
            Vector3 scale,
            Material material,
            bool keepCollider
        )
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = material;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null)
                {
                    Object.Destroy(col);
                }
            }

            return go;
        }
    }
}
