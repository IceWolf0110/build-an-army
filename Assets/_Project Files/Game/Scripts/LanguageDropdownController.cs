using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro; // Bắt buộc cho TextMeshPro Dropdown
using I2.Loc; // Bắt buộc cho I2 Localization

namespace Watermelon
{
    [RequireComponent(typeof(TMP_Dropdown))] 
public class LanguageDropdownController : MonoBehaviour
{
    private TMP_Dropdown languageDropdown;

    // Awake chạy trước Start, rất lý tưởng để lấy các component
    void Awake()
    {
        // Tự động lấy component Dropdown trên cùng GameObject mà script này được gắn vào
        languageDropdown = GetComponent<TMP_Dropdown>();
    }

    void Start()
    {
        // 1. Lấy danh sách ngôn ngữ từ I2
        List<string> allLanguages = LocalizationManager.GetAllLanguages();

        // 2. Xóa các lựa chọn cũ và thêm danh sách ngôn ngữ mới
        languageDropdown.ClearOptions();
        languageDropdown.AddOptions(allLanguages);

        // 3. Đặt giá trị mặc định cho Dropdown là ngôn ngữ hiện tại
        string currentLanguage = LocalizationManager.CurrentLanguage;
        int currentLanguageIndex = allLanguages.IndexOf(currentLanguage);
        if (currentLanguageIndex != -1)
        {
            languageDropdown.SetValueWithoutNotify(currentLanguageIndex);
        }

        // 4. Lắng nghe sự kiện thay đổi lựa chọn
        languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
    }

    public void OnLanguageChanged(int index)
    {
        string selectedLanguage = languageDropdown.options[index].text;
        LocalizationManager.CurrentLanguage = selectedLanguage;
        Debug.Log("Game language changed to: " + selectedLanguage);
    }

    void OnDestroy()
    {
        if (languageDropdown != null)
        {
            languageDropdown.onValueChanged.RemoveListener(OnLanguageChanged);
        }
    }
}
}
