using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PaperClip
{
    public enum BubbleResponseChoice
    {
        AcceptHelp,
        DeclineHelp,
        Cancel
    }

    public sealed partial class SpeechBubbleControl : UserControl
    {
        public event EventHandler<BubbleResponseChoice>? ChoiceSelected;
        public event EventHandler<string>? InputSubmitted;

        public SpeechBubbleControl()
        {
            InitializeComponent();
        }

        public void ShowPrompt(
            string observation,
            string question,
            string option1,
            string option2,
            string cancelLabel = "Cancel",
            bool showCancelButton = true)
        {
            ColorEmojiRenderer.SetText(ObservationText, observation);

            if (string.IsNullOrWhiteSpace(question))
            {
                QuestionText.Visibility = Visibility.Collapsed;
            }
            else
            {
                ColorEmojiRenderer.SetText(QuestionText, question);
                QuestionText.Visibility = Visibility.Visible;
            }

            AskInputPanel.Visibility = Visibility.Collapsed;
            OptionsPanel.Visibility = Visibility.Visible;
            ColorEmojiRenderer.SetText(Option1Text, option1);
            ColorEmojiRenderer.SetText(Option2Text, option2);
            CancelButton.Content = cancelLabel;
            BottomDivider.Visibility = showCancelButton ? Visibility.Visible : Visibility.Collapsed;
            CancelButton.Visibility = showCancelButton ? Visibility.Visible : Visibility.Collapsed;
            Visibility = Visibility.Visible;
        }

        public void ShowInputPrompt(
            string observation,
            string question,
            string submitLabel = "Ask Clippy!",
            string cancelLabel = "Cancel")
        {
            ColorEmojiRenderer.SetText(ObservationText, observation);
            ColorEmojiRenderer.SetText(QuestionText, question);
            QuestionText.Visibility = Visibility.Visible;
            OptionsPanel.Visibility = Visibility.Collapsed;
            AskInputBox.Text = string.Empty;
            AskSubmitButton.Content = submitLabel;
            AskInputPanel.Visibility = Visibility.Visible;
            CancelButton.Content = cancelLabel;
            BottomDivider.Visibility = Visibility.Visible;
            CancelButton.Visibility = Visibility.Visible;
            Visibility = Visibility.Visible;
        }

        public void FocusAskInputBox()
        {
            AskInputBox.Focus();
            Keyboard.Focus(AskInputBox);
        }

        public void ShowQuip(string message, string buttonLabel = "OK", bool showButton = true)
        {
            ColorEmojiRenderer.SetText(ObservationText, message);
            QuestionText.Visibility = Visibility.Collapsed;
            OptionsPanel.Visibility = Visibility.Collapsed;
            AskInputPanel.Visibility = Visibility.Collapsed;
            CancelButton.Content = buttonLabel;
            BottomDivider.Visibility = showButton ? Visibility.Visible : Visibility.Collapsed;
            CancelButton.Visibility = showButton ? Visibility.Visible : Visibility.Collapsed;
            Visibility = Visibility.Visible;
        }

        public void HideBubble()
        {
            AskInputPanel.Visibility = Visibility.Collapsed;
            Visibility = Visibility.Collapsed;
        }

        private void AskSubmitButton_Click(object sender, RoutedEventArgs e)
        {
            string query = AskInputBox.Text.Trim();
            InputSubmitted?.Invoke(this, string.IsNullOrWhiteSpace(query) ? "WHAT IS THE MEANING OF LIFE?" : query);
        }

        private void AskInputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                AskSubmitButton_Click(sender, e);
            }
            else if (e.Key == Key.Escape)
            {
                e.Handled = true;
                ChoiceSelected?.Invoke(this, BubbleResponseChoice.Cancel);
            }
        }

        private void Option1Button_Click(object sender, RoutedEventArgs e)
        {
            ChoiceSelected?.Invoke(this, BubbleResponseChoice.AcceptHelp);
        }

        private void Option2Button_Click(object sender, RoutedEventArgs e)
        {
            ChoiceSelected?.Invoke(this, BubbleResponseChoice.DeclineHelp);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            ChoiceSelected?.Invoke(this, BubbleResponseChoice.Cancel);
        }
    }
}
