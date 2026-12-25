using System.Linq;
using TMPro;
using UnityEngine;

namespace CompanyPet
{
    /// <summary>The dog's bed on this computer: cage, kennel or basket. In the shop the cage carries a price sign.</summary>
    internal sealed class CageView
    {
        readonly Transform root, door;
        readonly TextMeshPro sign;
        internal readonly Nest Nest;
        float open, grow = 1;

        /// <summary>fresh: it has just replaced another one, and springs up.</summary>
        internal CageView(Nest nest, bool fresh)
        {
            Nest = nest;
            if (fresh) grow = 0;
            root = new GameObject("Company Pet cage") { hideFlags = HideFlags.DontSave, layer = LayerMask.NameToLayer("Default") }.transform;
            if (nest.Door) door = Model.Build("props", root, "Cage")["Door"];
            else Model.Build("beds", root, nest.Bed.ToString());
            root.localScale = Vector3.one * nest.Scale;
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, nest.Solid / 2, 0) / nest.Scale;
            box.size = new Vector3(2 * nest.W, nest.Solid, 2 * nest.D) / nest.Scale;
            if (nest.Door) sign = Print(root);
        }

        static TextMeshPro Print(Transform parent)
        {
            var go = new GameObject("Sign", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0, .74f, .1f);
            go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            go.transform.localScale = Vector3.one * .01f;
            var t = go.AddComponent<TextMeshPro>();
            var font = CurrencyUI.instance && CurrencyUI.instance.Text ? CurrencyUI.instance.Text.font : null;
            if (!font && !t.font) font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f => f && f.material);
            if (font) t.font = font;
            t.rectTransform.sizeDelta = new Vector2(70, 22);
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true;
            t.fontSizeMin = 20;
            t.fontSizeMax = 90;
            t.color = new Color(1, .82f, .2f);
            t.text = "";
            return t;
        }

        internal void Draw(PetState s, float dt)
        {
            root.SetPositionAndRotation(s.Cage, s.CageTurn);
            if (grow < 1)
            {
                grow = Mathf.Min(1, grow + dt / .45f);
                float back = grow - 1; // a little too big, then right
                root.localScale = Vector3.one * (Nest.Scale * Mathf.Max(.05f, 1 + 2.7f * back * back * back + 1.7f * back * back));
            }
            if (!door) return;
            open = Mathf.Lerp(open, s.DoorOpen ? 1 : 0, 1 - Mathf.Exp(-9 * dt));
            door.localRotation = Quaternion.Euler(0, -112 * open, 0);
            string text = !s.Corner ? "" : (!s.Owned ? Lang.T("ADOPT ME", "ADOPTE-MOI") : s.Chip || s.Off ? Lang.T("REPAIR", "RÉPARATION") : Lang.T("NEW DOG", "NOUVEAU CHIEN")) + "\n<color=#5FE38A>$" + s.Price + "K</color>";
            if (sign.text != text) sign.text = text;
        }

        /// <summary>Out of the way at once, colliders included. The next Show() replaces it.</summary>
        internal bool Hidden => !root.gameObject.activeSelf;
        internal void Hide() => root.gameObject.SetActive(false);

        internal void Destroy()
        {
            if (!root) return;
            root.gameObject.SetActive(false); // its collider goes at once
            Object.Destroy(root.gameObject);
        }
    }
}
