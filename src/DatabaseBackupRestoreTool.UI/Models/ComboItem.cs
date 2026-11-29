namespace DatabaseBackupRestoreTool.UI.Models
{
    /// <summary>Display text plus value for ComboBox items.</summary>
    public sealed class ComboItem<T>
    {
        public ComboItem(string text, T value)
        {
            Text = text;
            Value = value;
        }

        public string Text { get; }

        public T Value { get; }

        public override string ToString()
        {
            return Text;
        }
    }
}
