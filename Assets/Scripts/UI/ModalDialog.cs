using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Модальне вікно: заголовок, текст, необов'язкове поле вводу і до трьох кнопок.
/// Поки воно відкрите, клік поза ним нічого не робить (затемнений фон ловить промені).
/// </summary>
public class ModalDialog : MonoBehaviour
{
    public struct Choice
    {
        public string Label;
        public Action<string> OnClick; // отримує текст поля вводу (або null)

        public Choice(string label, Action<string> onClick)
        {
            Label = label;
            OnClick = onClick;
        }

        public Choice(string label, Action onClick) : this(label, _ => onClick?.Invoke()) { }
    }

    public TMP_Text title;
    public TMP_Text message;
    public TMP_InputField input;
    public Button[] buttons;
    public TMP_Text[] buttonLabels;

    public bool IsOpen => gameObject.activeSelf;

    Choice[] choices;

    void Awake()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            buttons[i].onClick.AddListener(() => Pick(index));
        }
        if (input != null) input.onSubmit.AddListener(_ => Pick(0));
    }

    /// <summary>Повідомлення без поля вводу.</summary>
    public void Show(string titleText, string messageText, params Choice[] options) =>
        Open(titleText, messageText, null, options);

    /// <summary>Повідомлення з полем вводу (перша кнопка — підтвердження, і Enter теж).</summary>
    public void ShowInput(string titleText, string messageText, string initialText, params Choice[] options) =>
        Open(titleText, messageText, initialText ?? "", options);

    public void Close() => gameObject.SetActive(false);

    void Open(string titleText, string messageText, string inputText, Choice[] options)
    {
        choices = options;
        title.text = titleText;
        message.text = messageText;
        message.gameObject.SetActive(!string.IsNullOrEmpty(messageText));

        bool hasInput = inputText != null && input != null;
        if (input != null) input.gameObject.SetActive(hasInput);
        if (hasInput) input.text = inputText;

        for (int i = 0; i < buttons.Length; i++)
        {
            bool used = i < options.Length;
            buttons[i].gameObject.SetActive(used);
            if (used) buttonLabels[i].text = options[i].Label;
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (hasInput)
        {
            input.Select();
            input.ActivateInputField();
        }
    }

    void Pick(int index)
    {
        if (!IsOpen || choices == null || index >= choices.Length) return;
        string text = input != null && input.gameObject.activeSelf ? input.text : null;
        Choice choice = choices[index];
        Close();
        choice.OnClick?.Invoke(text);
    }
}
