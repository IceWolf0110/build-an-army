using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Watermelon;

namespace K2V.Scripts.UI
{
    public class UIMailItem : MonoBehaviour
    {
        [Tooltip("Text để hiển thị một phần nội dung mail trong danh sách")]
        [SerializeField] private TextMeshProUGUI previewText;
        [Tooltip("Nút để mở xem chi tiết mail")]
        [SerializeField] private Button openButton;
        [Tooltip("Nhãn 'Mới' để chỉ báo mail chưa đọc")]
        [SerializeField] private GameObject newLabel;

        private string _mailId;
        private string _fullContent;
        private UIMainMenu _mainMenu;

        public void Initialise(string mailId, string content, UIMainMenu mainMenu, bool isNew)
        {
            _mailId = mailId;
            _fullContent = content;
            _mainMenu = mainMenu;

            if (previewText != null)
            {
                // Hiển thị một đoạn ngắn của nội dung làm preview
                previewText.text = GetSnippet(content, 80); // Giới hạn 80 ký tự
            }

            if (newLabel != null)
            {
                newLabel.SetActive(isNew);
            }

            if (openButton != null)
            {
                openButton.onClick.RemoveAllListeners(); // Xóa listener cũ để tránh gọi nhiều lần
                openButton.onClick.AddListener(OnOpenMail);
            }
        }

        private void OnOpenMail()
        {
            // Gọi đến UIMainMenu để hiển thị chi tiết và đánh dấu đã đọc
            _mainMenu?.ShowMailDetail(_mailId, _fullContent);

            // Ẩn nhãn "Mới" ngay lập tức
            if (newLabel != null)
            {
                newLabel.SetActive(false);
            }
        }

        private string GetSnippet(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLength) return text;
            return text.Substring(0, maxLength) + "...";
        }
    }
}