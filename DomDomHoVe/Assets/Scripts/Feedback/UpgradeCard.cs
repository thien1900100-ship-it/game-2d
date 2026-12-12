using System.Collections;
using TMPro;
using UnityEngine;

namespace DomDom
{
    /// <summary>Một thẻ nâng cấp trong Kho Trang Bị.</summary>
    public class UpgradeCard : MonoBehaviour
    {
        [SerializeField] UpgradeId upgrade;
        [SerializeField] UnityEngine.UI.Button button;
        [SerializeField] UnityEngine.UI.Image background;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text levelText;
        [SerializeField] TMP_Text descriptionText;
        [SerializeField] TMP_Text costText;
        [SerializeField] TMP_Text keyText;

        public UpgradeId Upgrade => upgrade;
        public UnityEngine.UI.Button Button => button;
        public string CostLabel => costText != null ? costText.text : string.Empty;

        Coroutine anim;

        public void Setup(UpgradeId id, int index)
        {
            upgrade = id;
            if (keyText != null) keyText.text = (index + 1).ToString();
            if (titleText != null) titleText.text = UpgradeShop.Title(id);
            if (descriptionText != null) descriptionText.text = UpgradeShop.Description(id);
        }

        public void Refresh(UpgradeShop shop, PlayerController player)
        {
            bool maxed = shop.IsMaxed(upgrade);
            bool available = shop.IsAvailable(upgrade);
            bool afford = shop.CanAfford(upgrade);

            if (levelText != null)
            {
                levelText.text = upgrade == UpgradeId.Heal
                    ? "Máu " + player.Health.HP + "/" + player.Health.MaxHP
                    : "Cấp " + shop.Level(upgrade) + "/" + UpgradeShop.MaxLevel(upgrade);
            }

            if (costText != null)
            {
                if (maxed) costText.text = "TỐI ĐA";
                else if (!available) costText.text = "ĐẦY MÁU";
                else costText.text = shop.Cost(upgrade) + " Giọt Sáng";
                costText.color = afford ? Palette.Lantern : Palette.WithAlpha(Palette.Paper, 0.45f);
            }

            if (background != null)
                background.color = afford ? Palette.Mix(Palette.FarForest, Palette.MothViolet, 0.35f) : Palette.Mix(Palette.FarForest, Palette.Abyss, 0.35f);
            if (titleText != null)
                titleText.color = available ? Palette.Paper : Palette.WithAlpha(Palette.Paper, 0.5f);
        }

        public void Pop()
        {
            Animate(PopRoutine());
        }

        public void Shake()
        {
            Animate(ShakeRoutine());
        }

        void Animate(IEnumerator routine)
        {
            if (!gameObject.activeInHierarchy)
                return;
            if (anim != null)
                StopCoroutine(anim);
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
            anim = StartCoroutine(routine);
        }

        IEnumerator PopRoutine()
        {
            yield return Ease.Tween(0.25f, t => transform.localScale = Vector3.one * Mathf.LerpUnclamped(1.12f, 1f, t), Ease.OutBack);
            anim = null;
        }

        IEnumerator ShakeRoutine()
        {
            yield return Ease.Tween(0.3f, t => transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 6f) * 4f * (1f - t)), Ease.Linear);
            transform.localRotation = Quaternion.identity;
            anim = null;
        }
    }
}
