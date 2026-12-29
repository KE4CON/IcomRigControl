namespace IcomRigControl.Services;

/// <summary>Adds newly decoded text to a window's running text, honoring the sender's backspaces.</summary>
public static class ReceivedText
{
    public static string Append(string current, string added, int maxLength = 4000)
    {
        var text = new System.Text.StringBuilder(current);
        foreach (char c in added)
        {
            if (c != '\b') text.Append(c);
            else if (text.Length > 0 && text[^1] != '\n') text.Length--;
        }
        if (text.Length > maxLength) text.Remove(0, text.Length - maxLength);
        return text.ToString();
    }
}
