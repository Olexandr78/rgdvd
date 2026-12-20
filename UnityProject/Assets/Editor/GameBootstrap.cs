using UnityEditor;
using UnityEngine;

namespace RGDVD
{
    public static class GameBootstrap
    {
        private static Material MakeMaterial(Color color, float metallic = 0f, float smoothness = 0.25f)
        {
            Shader shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.color = color;
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", smoothness);
            return material;
        }

        private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material, Transform parent = null)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.position = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }

        public static void CreateWorld()
        {
            Material asphalt = MakeMaterial(new Color(0.045f, 0.055f, 0.075f), 0.05f, 0.18f);
            Material sidewalk = MakeMaterial(new Color(0.20f, 0.22f, 0.25f));
            Material concrete = MakeMaterial(new Color(0.12f, 0.15f, 0.20f));
            Material glass = MakeMaterial(new Color(0.035f, 0.12f, 0.20f), 0.35f, 0.8f);
            Material paint = MakeMaterial(new Color(0.68f, 0.055f, 0.035f), 0.62f, 0.72f);
            Material rubber = MakeMaterial(new Color(0.012f, 0.014f, 0.018f));
            Material neon = MakeMaterial(new Color(0.02f, 0.7f, 1f));
            neon.EnableKeyword("_EMISSION");
            neon.SetColor("_EmissionColor", new Color(0.02f, 0.7f, 1f) * 2.4f);

            Cube("Midnight ground", new Vector3(0, -0.7f, 0), new Vector3(520, 1, 520), concrete);
            for (int i = -2; i <= 2; i++)
            {
                float z = i * 70f;
                Cube("East-West boulevard", new Vector3(0, -0.12f, z), new Vector3(520, 0.22f, 17f), asphalt);
                Cube("North-South boulevard", new Vector3(z, -0.10f, 0), new Vector3(17f, 0.24f, 520), asphalt);
                Cube("Boulevard sidewalk N", new Vector3(0, 0.02f, z + 10f), new Vector3(520, 0.35f, 3f), sidewalk);
                Cube("Boulevard sidewalk S", new Vector3(0, 0.02f, z - 10f), new Vector3(520, 0.35f, 3f), sidewalk);
            }

            System.Random random = new System.Random(78241);
            for (int x = -4; x <= 4; x++)
            for (int z = -4; z <= 4; z++)
            {
                if (Mathf.Abs(x) < 1 && Mathf.Abs(z) < 1) continue;
                float px = x * 58f + 27f;
                float pz = z * 58f + 27f;
                float width = 23f + (float)random.NextDouble() * 13f;
                float depth = 22f + (float)random.NextDouble() * 13f;
                float height = 12f + (float)random.NextDouble() * 42f;
                Material facade = MakeMaterial(Color.Lerp(new Color(0.055f, 0.075f, 0.11f), new Color(0.22f, 0.25f, 0.31f), (float)random.NextDouble()));
                Cube("City building", new Vector3(px, height * 0.5f, pz), new Vector3(width, height, depth), facade);
                for (int floor = 2; floor < height / 4f; floor++)
                for (int side = -1; side <= 1; side += 2)
                {
                    if (random.NextDouble() < 0.34) continue;
                    Cube("Lit facade window", new Vector3(px + side * (width * 0.5f + 0.015f), floor * 3.2f, pz),
                        new Vector3(0.035f, 1.25f, 1.65f), random.NextDouble() > 0.4 ? neon : glass);
                }
            }

            GameObject carRoot = new GameObject("Player Volga GT");
            carRoot.transform.position = new Vector3(0, 1.1f, -18f);
            Rigidbody rb = carRoot.AddComponent<Rigidbody>();
            rb.mass = 1420f;
            BoxCollider collider = carRoot.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, 0.65f, 0);
            collider.size = new Vector3(1.9f, 1.2f, 4.5f);
            Transform chassis = new GameObject("Suspension chassis").transform;
            chassis.SetParent(carRoot.transform, false);
            Cube("Body", new Vector3(0, 1.1f, 0), new Vector3(1.85f, 0.72f, 4.45f), paint, chassis);
            Cube("Roof", new Vector3(0, 1.88f, -0.15f), new Vector3(1.55f, 0.68f, 2.05f), paint, chassis);
            Cube("Windshield", new Vector3(0, 1.9f, 0.94f), new Vector3(1.48f, 0.48f, 0.06f), glass, chassis);
            Cube("Rear glass", new Vector3(0, 1.9f, -1.22f), new Vector3(1.48f, 0.48f, 0.06f), glass, chassis);

            Transform[] wheels = new Transform[4];
            Transform[] frontWheels = new Transform[2];
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float side = i % 2 == 0 ? -1f : 1f;
                GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = front ? "Front wheel" : "Rear wheel";
                wheel.transform.SetParent(carRoot.transform, false);
                wheel.transform.localPosition = new Vector3(side * 0.98f, 0.52f, front ? 1.48f : -1.48f);
                wheel.transform.localRotation = Quaternion.Euler(0, 0, 90);
                wheel.transform.localScale = new Vector3(0.88f, 0.22f, 0.88f);
                wheel.GetComponent<Renderer>().sharedMaterial = rubber;
                wheels[i] = wheel.transform;
                if (front) frontWheels[i] = wheel.transform;
            }
            VehicleController controller = carRoot.AddComponent<VehicleController>();
            SerializedObject serialized = new SerializedObject(controller);
            serialized.FindProperty("visualChassis").objectReferenceValue = chassis;
            serialized.FindProperty("wheels").arraySize = wheels.Length;
            for (int i = 0; i < wheels.Length; i++)
                serialized.FindProperty("wheels").GetArrayElementAtIndex(i).objectReferenceValue = wheels[i];
            serialized.FindProperty("frontWheels").arraySize = frontWheels.Length;
            for (int i = 0; i < frontWheels.Length; i++)
                serialized.FindProperty("frontWheels").GetArrayElementAtIndex(i).objectReferenceValue = frontWheels[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject cameraObject = new GameObject("Chase camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 650f;
            camera.fieldOfView = 70f;
            AudioListener listener = cameraObject.AddComponent<AudioListener>();
            ChaseCamera chase = cameraObject.AddComponent<ChaseCamera>();
            chase.SetTarget(carRoot.transform);
            cameraObject.transform.position = new Vector3(0, 5, -28);

            RenderSettings.ambientLight = new Color(0.075f, 0.09f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.018f, 0.03f, 0.065f);
            RenderSettings.fogDensity = 0.0018f;
            GameObject moonObject = new GameObject("Moonlight");
            Light moon = moonObject.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.38f, 0.48f, 0.78f);
            moon.intensity = 0.48f;
            moonObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            GameObject hudObject = new GameObject("Race HUD");
            RaceHUD hud = hudObject.AddComponent<RaceHUD>();
            SerializedObject hudSerialized = new SerializedObject(hud);
            hudSerialized.FindProperty("car").objectReferenceValue = controller;
            hudSerialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
