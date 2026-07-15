// Assets/_Project/Scripts/Runtime/DecisionPanelPresenter.cs
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DC.Data;

namespace DC.Runtime {
    /// <summary>Attached to each panel prefab in a DecisionBranch. Binds text and click event.</summary>
    public class DecisionPanelPresenter : MonoBehaviour {
        [SerializeField] TMP_Text letterLabel;
        [SerializeField] TMP_Text choiceText;
        [SerializeField] Button selectButton;

        Action onSelect;

        public void Bind(DecisionOption option, Action selectCallback) {
            if (letterLabel != null) letterLabel.text = option.letter;
            if (choiceText != null)
                choiceText.text = LocaleService.Get(option.localizationKey);
            onSelect = selectCallback;
            if (selectButton != null) {
                selectButton.onClick.RemoveAllListeners();
                selectButton.onClick.AddListener(InvokeSelect);
            }
        }

        void InvokeSelect() {
            UiSfx.Click();
            onSelect?.Invoke();
            var group = transform.parent != null ? transform.parent.GetComponent<CanvasGroup>() : null;
            if (group != null) group.interactable = false;
        }
    }
}
