using UnityEngine;

namespace SeeNone
{
    internal sealed class IslandPlayer
    {
        private readonly Transform body;
        private readonly Transform head;
        private readonly CharacterController controller;
        private readonly Light torch;
        private readonly Transform torchModel, lanternModel;
        private bool upgraded;
        private readonly AudioSource step;
        private float verticalSpeed, yaw, pitch, stride;
        private bool crouching;
        private Transform axeModel;
        private float axeSwing;

        public Camera View { get; }
        public Collider BodyCollider => controller;
        public Vector3 Position => body.position;
        public float Yaw => yaw;
        public bool Swimming { get; private set; }
        public bool Submerged { get; private set; }
        public bool Sprinting { get; private set; }
        public bool TorchOn => torch.enabled;

        public IslandPlayer(Transform root)
        {
            var player = new GameObject("Ada gezgini");
            player.layer = 2;
            body = player.transform;
            body.SetParent(root, false);
            controller = player.AddComponent<CharacterController>();
            controller.height = 1.74f;
            controller.radius = 0.28f;
            controller.center = new Vector3(0f, 0.92f, 0f);
            controller.stepOffset = 0.34f;
            controller.slopeLimit = 53f;
            controller.skinWidth = 0.035f;
            controller.minMoveDistance = 0f;

            head = new GameObject("Birinci şahıs kamerası").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0f, 1.58f, 0f);
            View = head.gameObject.AddComponent<Camera>();
            View.fieldOfView = 65f;
            View.nearClipPlane = 0.045f;
            View.farClipPlane = 360f;
            View.clearFlags = CameraClearFlags.Skybox;
            View.depthTextureMode = DepthTextureMode.Depth;
            View.allowHDR = false;
            View.allowMSAA = true;
            head.gameObject.AddComponent<AudioListener>();
            head.gameObject.tag = "MainCamera";

            var torchObject = new GameObject("El feneri ışığı");
            torchObject.transform.SetParent(head, false);
            torchObject.transform.localPosition = new Vector3(0.19f, -0.13f, 0.28f);
            torch = torchObject.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.color = new Color(0.91f, 0.91f, 0.80f);
            torch.range = 24f;
            torch.spotAngle = 62f;
            torch.innerSpotAngle = 34f;
            torch.intensity = 2.8f;
            torch.enabled = false;
            torchModel = MakeTorch(head);
            lanternModel=TideKit.Put("Lantern",head,new Vector3(.265f,-.34f,.51f),true);
            lanternModel.localScale=Vector3.one*.72f;
            lanternModel.gameObject.SetActive(false);

            step = player.AddComponent<AudioSource>();
            step.playOnAwake = false;
            step.spatialBlend = 0f;
            step.clip = Resources.Load<AudioClip>("Audio/Step");
        }

        public void Spawn(Vector3 position, float facing)
        {
            controller.enabled = false;
            body.position = position;
            yaw = facing;
            pitch = 7f;
            crouching = false;
            stride = 0f;
            axeSwing = 0f;
            if (axeModel != null)
                axeModel.gameObject.SetActive(false);
            head.localPosition = Vector3.up * 1.58f;
            controller.height = 1.74f;
            controller.center = new Vector3(0f, 0.92f, 0f);
            controller.enabled = true;
            Swimming = false;
            Submerged = false;
            Sprinting = false;
            body.rotation = Quaternion.Euler(0f, yaw, 0f);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            verticalSpeed = 0f;
        }

        public void Tick(IslandControls input, float dt, float tide)
        {
            if (axeSwing > 0f)
            {
                axeSwing = Mathf.Max(0f, axeSwing - dt);
                float reach = Mathf.Sin((1f - axeSwing / 0.32f) * Mathf.PI);
                axeModel.localPosition = new Vector3(0.38f - 0.21f * reach, -0.49f + 0.31f * reach, 0.53f);
                axeModel.localRotation = Quaternion.Euler(16f + 39f * reach, -23f, -47f - 22f * reach);
                if (axeSwing <= 0f)
                    axeModel.gameObject.SetActive(false);
            }
            yaw = Mathf.Repeat(yaw + input.Look.x, 360f);
            pitch = Mathf.Clamp(pitch - input.Look.y, -79f, 79f);
            body.rotation = Quaternion.Euler(0f, yaw, 0f);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            if (input.Crouch && (!crouching || !Physics.CheckSphere(body.position + Vector3.up * 1.56f, 0.23f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)))
            {
                crouching = !crouching;
                controller.height = crouching ? 1.19f : 1.74f;
                controller.center = Vector3.up * (controller.height * 0.5f + 0.05f);
            }
            if (input.Torch)
                SetTorch(!torch.enabled);

            Swimming = body.position.y < tide - 0.56f;
            Sprinting = input.Sprint && !Swimming && !crouching && input.Move.sqrMagnitude > 0.05f;
            float speed = Swimming ? 1.62f : Sprinting ? 6.05f : crouching ? 2.02f : 3.95f;
            Vector3 plan = (body.right * input.Move.x + body.forward * input.Move.y) * speed;
            if (Swimming)
                verticalSpeed = Mathf.Clamp((tide - 0.66f - body.position.y) * 4f, -2f, 3f);
            else
            {
                if (controller.isGrounded)
                    verticalSpeed = input.Jump && !crouching ? 5.15f : -1.8f;
                else
                    verticalSpeed = Mathf.Max(-17f, verticalSpeed - dt * 16.6f);
            }
            controller.Move((plan + Vector3.up * verticalSpeed) * dt);

            if (controller.isGrounded && !Swimming && input.Move.sqrMagnitude > 0.04f)
            {
                stride += dt * speed * input.Move.magnitude;
                if (stride >= (Sprinting ? 2.62f : 2.07f))
                {
                    stride = 0f;
                    if (step.clip != null)
                    {
                        step.pitch = Random.Range(0.86f, 1.14f);
                        step.PlayOneShot(step.clip, crouching ? 0.16f : 0.33f);
                    }
                }
            }
            else
                stride = 0f;

            float eye = crouching && !Swimming ? 1.05f : 1.58f;
            float movement = Mathf.Sin(stride * Mathf.PI) * 0.035f;
            head.localPosition = new Vector3(0f,
                Mathf.Lerp(head.localPosition.y, eye + movement, dt * 11f), 0f);
            Submerged = View.transform.position.y < tide - 0.04f;
        }

        public void SetAxeModel(Transform model)
        {
            axeModel = model;
            axeModel.gameObject.SetActive(false);
        }

        public void SwingAxe()
        {
            axeSwing = 0.32f;
            axeModel.localPosition = new Vector3(0.38f, -0.49f, 0.53f);
            axeModel.gameObject.SetActive(true);
        }

        public void SetTorch(bool on)
        {
            torch.enabled = on;
            torchModel.gameObject.SetActive(on && !upgraded);
            lanternModel.gameObject.SetActive(on && upgraded);
        }

        public void SetLantern(bool ready)
        {
            upgraded=ready;
            SetTorch(torch.enabled);
            torch.color=ready?new Color(1,.78f,.49f):new Color(.91f,.91f,.80f);
            torch.range = ready ? 32f : 19f;
            torch.spotAngle = ready ? 86f : 62f;
            torch.intensity = ready ? 3.1f : 2.5f;
        }

        private static Transform MakeTorch(Transform parent)
        {
            var holder = new GameObject("Fener gövdesi").transform;
            holder.SetParent(parent, false);
            holder.localPosition = new Vector3(0.24f, -0.23f, 0.45f);
            holder.localRotation = Quaternion.Euler(83f, 0f, -9f);
            var material = new Material(Resources.Load<Shader>("IslandSurface"))
                { color = new Color(0.08f, 0.10f, 0.091f) };
            Mesh cylinder = IslandArt.Cylinder(12, 1f);
            Cylinder(holder, cylinder, material, Vector3.zero, new Vector3(0.062f, 0.119f, 0.062f));
            Cylinder(holder, cylinder, material, new Vector3(0f, 0.118f, 0f), new Vector3(0.088f, 0.043f, 0.088f));
            holder.gameObject.SetActive(false);
            return holder;
        }

        private static void Cylinder(Transform root, Mesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            var renderer = IslandMeshes.CreateRenderer("Fener", root, mesh, material);
            renderer.transform.localPosition = position - Vector3.up * scale.y;
            renderer.transform.localScale = new Vector3(scale.x, 2f * scale.y, scale.z);
        }
    }
}
