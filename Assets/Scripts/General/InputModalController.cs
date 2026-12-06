using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class InputModalController : ModalController
{
    [Header("Input")]
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private TMP_Text errorText;
    [SerializeField] private Button confirmButton;

    [Header("Validation")]
    [SerializeField, Min(0)] private int minLength = 3;
    [SerializeField, Min(0)] private int maxLength = 16;
    [SerializeField] private string errorMessage = "Input inválido.";

    [Header("Input Events")]
    [SerializeField] private UnityEvent<string> onInputConfirm;

    private void Awake()
    {
        inputField.onValueChanged.AddListener(ValidateInput);
    }

    public override void Open()
    {
        if (IsOpen)
            return;

        inputField.SetTextWithoutNotify("");
        errorText.text = "";
        confirmButton.interactable = IsValid("");

        base.Open();
    }

    public override void Confirm()
    {
        if (!IsOpen)
            return;

        string text = inputField.text.Trim();

        if (!IsValid(text))
        {
            ValidateInput(text);
            return;
        }

        Close();
        onInputConfirm?.Invoke(text);
    }

    private bool IsValid(string text)
    {
        int length = text.Trim().Length;

        return length >= minLength &&
               (maxLength == 0 || length <= maxLength);
    }

    private void ValidateInput(string text)
    {
        bool isValid = IsValid(text);

        errorText.text = isValid ? "" : errorMessage;
        confirmButton.interactable = isValid;
    }

    private void OnDestroy()
    {
        inputField.onValueChanged.RemoveListener(ValidateInput);
    }
}