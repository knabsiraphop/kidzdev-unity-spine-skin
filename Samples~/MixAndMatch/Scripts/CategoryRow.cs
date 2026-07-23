using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KidzDev.Unity.SpineSkin.Samples.MixAndMatch
{
    public sealed class CategoryRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text categoryLabel;
        [SerializeField] private TMP_Text valueLabel;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;

        private IReadOnlyList<string> skins;
        private int index;
        private Action<int> onIndexChanged;

        public void Bind(string category, IReadOnlyList<string> skinNames, Action<int> indexChanged)
        {
            skins = skinNames;
            onIndexChanged = indexChanged;
            index = 0;

            categoryLabel.text = category;
            valueLabel.text = skins[index];

            prevButton.onClick.RemoveAllListeners();
            nextButton.onClick.RemoveAllListeners();
            prevButton.onClick.AddListener(() => Move(-1));
            nextButton.onClick.AddListener(() => Move(1));
        }

        private void Move(int delta)
        {
            index = (index + delta + skins.Count) % skins.Count;
            valueLabel.text = skins[index];
            onIndexChanged?.Invoke(index);
        }
    }
}
