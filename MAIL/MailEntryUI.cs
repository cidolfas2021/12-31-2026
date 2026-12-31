using UnityEngine;
using UnityEngine.UI;

namespace uMMORPG
{
    public class MailEntryUI : MonoBehaviour
    {
        public Text senderText;
        public Text dateText;
        public Text subjectText; // <-- Add this
        public Button selectButton;

        private MailMessage mail;

        public void Setup(MailMessage mail, System.Action onSelect)
        {
            subjectText.text = mail.subject;
            this.mail = mail;
            senderText.text = mail.sender;

            if (System.DateTime.TryParse(mail.sentAt, out var date))
                dateText.text = date.ToString("MMM dd yyyy HH:mm");
            else
                dateText.text = mail.sentAt; // fallback

            selectButton.onClick.AddListener(() => onSelect?.Invoke());
        }
    }
}