using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using KidzDev.Unity.SpineSkin;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KidzDev.Unity.SpineSkin.Samples.MixAndMatch
{
    public sealed class MixAndMatchDemoController : MonoBehaviour
    {
        [SerializeField] private SkeletonAnimation skeletonAnimation;
        [SerializeField] private string baseSkinName = "skin-base";
        [SerializeField] private RectTransform rowContainer;
        [SerializeField] private CategoryRow rowTemplate;
        [SerializeField] private Toggle repackToggle;
        [SerializeField] private TMP_Text statusText;

        private SkinComposer composer;
        private ISkinCatalog catalog;
        private readonly List<CategoryRow> rows = new List<CategoryRow>();

        private void Start()
        {
            composer = SkinComposer.For(skeletonAnimation);
            composer.SetBaseSkin(baseSkinName);

            Spine.SkeletonData data = skeletonAnimation.skeletonDataAsset.GetSkeletonData(false);
            catalog = new SkeletonDataSkinCatalog(data);

            BuildRows();

            if (repackToggle != null)
                repackToggle.onValueChanged.AddListener(_ => Apply());

            Apply();
        }

        private void OnDestroy() => composer?.Dispose();

        private void BuildRows()
        {
            rowTemplate.gameObject.SetActive(false);

            foreach (string category in catalog.Categories)
            {
                IReadOnlyList<string> skins = catalog.GetSkins(category);
                if (skins.Count == 0)
                    continue;

                CategoryRow row = Instantiate(rowTemplate, rowContainer);
                row.gameObject.SetActive(true);
                row.Bind(category, skins, index =>
                {
                    composer.SetPart(category, skins[index]);
                    Apply();
                });
                rows.Add(row);

                composer.SetPart(category, skins[0]);
            }
        }

        private void Apply()
        {
            ApplyAsync().Forget();
        }

        private async UniTaskVoid ApplyAsync()
        {
            bool repack = repackToggle != null && repackToggle.isOn;
            SkinApplyResult result = await composer.ApplyAsync(repack: repack, ct: this.GetCancellationTokenOnDestroy());

            if (statusText == null)
                return;

            statusText.text = result.IsSuccess
                ? (repack ? "OK (repacked)" : "OK")
                : $"Failed: {result.Outcome} ({result.Category}/{result.SkinName})";
        }
    }
}
