using Auto67.UI;

namespace Auto67.Forms;

internal sealed class RecordEditor : Form
{
    private readonly Label error;
    private readonly FlowLayoutPanel actions;

    internal RecordEditor(string title, params (string Caption, Control Input)[] fields)
    {
        Text = title;
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var layout = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            Padding = new Padding(22),
            MinimumSize = new Size(450, 0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var heading = WorkshopUi.Label(title, 16, FontStyle.Bold);
        heading.Margin = new Padding(0, 0, 0, 15);
        layout.Controls.Add(heading);
        foreach (var (caption, input) in fields)
        {
            var label = WorkshopUi.Label(caption);
            label.Margin = new Padding(0, 0, 0, 4);
            input.AccessibleName = caption;
            input.Dock = DockStyle.Top;
            input.Margin = new Padding(0, 0, 0, 12);
            layout.Controls.Add(label);
            layout.Controls.Add(input);
        }

        error = WorkshopUi.Label("");
        error.MaximumSize = new Size(406, 0);
        error.ForeColor = WorkshopUi.Danger;
        error.Margin = new Padding(0, 0, 0, 10);
        error.Visible = false;
        layout.Controls.Add(error);

        actions = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        var save = WorkshopUi.Button("Salvesta", () => SaveRequested?.Invoke(), primary: true);
        var cancel = WorkshopUi.Button("Loobu", () => DialogResult = DialogResult.Cancel);
        cancel.CausesValidation = false;
        actions.Controls.AddRange([save, cancel]);
        layout.Controls.Add(actions);
        Controls.Add(layout);
        AcceptButton = save;
        CancelButton = cancel;
    }

    internal event Action? SaveRequested;

    internal void SetSubmitText(string text) => ((Button)AcceptButton!).Text = text;

    internal void AddAction(string text, Action click) => actions.Controls.Add(WorkshopUi.Button(text, click));

    internal void ShowError(string message)
    {
        error.Text = message;
        error.Visible = true;
    }

    internal static TextBox TextField(int limit, string? text) => new()
    {
        MaxLength = limit,
        Text = text ?? ""
    };

    internal static ComboBox Choices<T>(List<T> items, int? selectedId, string labelProperty, string idProperty)
    {
        var choices = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            BindingContext = new BindingContext(),
            DisplayMember = labelProperty,
            ValueMember = idProperty,
            DataSource = items
        };
        choices.SelectedValue = selectedId ?? -1;
        return choices;
    }

    internal static int SelectedId(ComboBox choices, string message) =>
        choices.SelectedValue is int id ? id : throw new ArgumentException(message);
}
