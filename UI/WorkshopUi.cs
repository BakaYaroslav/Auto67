namespace Auto67.UI;

internal static class WorkshopUi
{
    internal static readonly Color Navy = Color.FromArgb(16, 44, 72);
    internal static readonly Color Ink = Color.FromArgb(22, 43, 64);
    internal static readonly Color Muted = Color.FromArgb(84, 99, 116);
    internal static readonly Color Canvas = Color.FromArgb(239, 244, 249);
    internal static readonly Color Line = Color.FromArgb(217, 225, 233);
    internal static readonly Color Blue = Color.FromArgb(20, 101, 165);
    internal static readonly Color Danger = Color.FromArgb(155, 44, 44);

    internal static Label Label(string text, float size = 10, FontStyle style = FontStyle.Regular) => new()
    {
        Text = text,
        AutoSize = true,
        Font = new Font("Segoe UI", size, style),
        ForeColor = Ink,
        Margin = Padding.Empty
    };

    internal static Button Button(string text, Action click, bool primary = false)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(92, 35),
            Padding = new Padding(12, 0, 12, 0),
            Margin = new Padding(6, 0, 0, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Blue : Color.White,
            ForeColor = primary ? Color.White : Ink,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderColor = primary ? Blue : Line;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(16, 84, 138) : Canvas;
        button.FlatAppearance.MouseDownBackColor = primary ? Navy : Line;
        button.Click += (_, _) => click();
        return button;
    }

    internal static DataGridViewTextBoxColumn Column(string property, string header, int weight = 100, string? format = null)
    {
        var column = new DataGridViewTextBoxColumn
        {
            DataPropertyName = property,
            HeaderText = header,
            FillWeight = weight,
            MinimumWidth = 72,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        if (format is not null)
            column.DefaultCellStyle.Format = format;
        return column;
    }

    internal static DataGridView Grid(params DataGridViewColumn[] columns)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false,
            BorderStyle = BorderStyle.None,
            BackgroundColor = Color.White,
            GridColor = Line,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 38,
            Margin = Padding.Empty
        };
        grid.RowTemplate.Height = 36;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Canvas;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Canvas;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
        grid.DefaultCellStyle.ForeColor = Ink;
        grid.DefaultCellStyle.BackColor = Color.White;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(208, 229, 248);
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.DefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247, 249, 251);
        grid.Columns.AddRange(columns);
        return grid;
    }
}
