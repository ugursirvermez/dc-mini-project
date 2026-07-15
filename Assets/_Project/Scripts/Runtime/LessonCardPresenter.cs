// Assets/_Project/Scripts/Runtime/LessonCardPresenter.cs
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DC.Data;

namespace DC.Runtime {
    public class LessonCardPresenter : MonoBehaviour {
        [SerializeField] TMP_Text titleLabel;
        [SerializeField] TMP_Text bodyLabel;
        [SerializeField] Image iconImage;
        [SerializeField] Button selectButton;

        Action onSelect;

        public void Bind(LessonCard lesson, Action selectCallback) {
            if (titleLabel != null) titleLabel.text = LocaleService.Get(lesson.titleLocalizationKey);
            if (bodyLabel  != null) bodyLabel.text  = LocaleService.Get(lesson.bodyLocalizationKey);
            onSelect = selectCallback;
            if (selectButton != null) {
                selectButton.onClick.RemoveAllListeners();
                selectButton.onClick.AddListener(() => { UiSfx.Click(); onSelect?.Invoke(); });
            }
        }
    }
}
