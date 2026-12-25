using UnityEngine;

namespace CompanyPet
{
    /// <summary>The open toolbox that waits for a player when the dog may grow, under a floating arrow seen from the whole truck.</summary>
    internal sealed class KitView
    {
        readonly Transform root, arrow;
        readonly Material glow;
        readonly Light lamp;
        static readonly Color mint = new Color(.1f, .92f, .7f);

        internal KitView(PetState s)
        {
            root = new GameObject("Company Pet kit") { hideFlags = HideFlags.DontSave, layer = LayerMask.NameToLayer("Default") }.transform;
            root.SetPositionAndRotation(s.Kit, Quaternion.Euler(0, s.KitYaw, 0));
            Model.Build("beds", root, "Kit");
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, .09f, -.02f);
            box.size = new Vector3(.33f, .18f, .24f);
            arrow = Model.Build("beds", root, "Arrow")["Arrow"];
            glow = Model.Copy("beds", .3f);
            glow.mainTexture = null;
            glow.color = mint;
            glow.EnableKeyword("_EMISSION");
            arrow.GetComponent<Renderer>().sharedMaterial = glow;
            lamp = Model.Node("Lamp", root, new Vector3(0, .5f, .15f)).gameObject.AddComponent<Light>();
            lamp.color = mint;
            lamp.range = 2.2f;
            lamp.shadows = LightShadows.None;
        }

        internal void Draw()
        {
            float beat = .5f + .5f * Mathf.Sin(Time.time * 2.6f);
            arrow.localPosition = new Vector3(0, .36f + .05f * beat, 0);
            var cam = Camera.main;
            var to = cam ? Vector3.ProjectOnPlane(cam.transform.position - arrow.position, Vector3.up) : Vector3.zero;
            if (to.sqrMagnitude > .01f) arrow.rotation = Quaternion.LookRotation(to);
            glow.SetColor("_EmissionColor", mint * (.55f + .4f * beat));
            lamp.intensity = .7f + .6f * beat;
        }

        internal void Destroy()
        {
            Object.Destroy(glow);
            if (!root) return;
            root.gameObject.SetActive(false); // its collider goes at once
            Object.Destroy(root.gameObject);
        }
    }
}
