using System.Linq;
using TMPro;
using UnityEngine;

namespace CompanyPet
{
    /// <summary>The cage on this computer. In the shop it carries a price sign.</summary>
    internal sealed class CageView
    {
        readonly Transform root, door;
        readonly TextMeshPro sign;
        float open;

        internal CageView()
        {
            root = new GameObject("Company Pet cage") { hideFlags = HideFlags.DontSave, layer = LayerMask.NameToLayer("Default") }.transform;
            door = Model.Build("props", root, "Cage")["Door"];
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, .29f, 0);
            box.size = new Vector3(.47f, .58f, .6f);
            sign = Print(root);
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
            open = Mathf.Lerp(open, s.DoorOpen ? 1 : 0, 1 - Mathf.Exp(-9 * dt));
            door.localRotation = Quaternion.Euler(0, -112 * open, 0);
            string text = !s.Corner ? "" : (!s.Owned ? Lang.T("ADOPT ME", "ADOPTE-MOI") : s.Chip || s.Off ? Lang.T("REPAIR", "RÉPARATION") : Lang.T("NEW DOG", "NOUVEAU CHIEN")) + "\n<color=#5FE38A>$" + s.Price + "K</color>";
            if (sign.text != text) sign.text = text;
        }

        internal void Destroy() { if (root) Object.Destroy(root.gameObject); }
    }
}
