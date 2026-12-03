namespace Auto67.UI;

internal sealed class RegistrySection<T> : UserControl where T : class
{
    private readonly DataGridView grid;
    private readonly Button add;
    private readonly Button edit;
    private readonly Button delete;
    private readonly Label empty;
    private readonly Action<T?> onEdit;
    private readonly Action<T> onDelete;

    internal RegistrySection(string title, string addText, string emptyText,
        Action<T?> onEdit, Action<T> onDelete, params DataGridViewColumn[] columns)
    {
        this.onEdit = onEdit;
        this.onDelete = onDelete;
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(14, 8, 14, 8);
        Margin = Padding.Empty;

        grid = WorkshopUi.Grid(columns);
        grid.AccessibleName = title;
        add = WorkshopUi.Button(addText, () => onEdit(null), primary: true);
        edit = WorkshopUi.Button("Muuda", Edit);
        delete = WorkshopUi.Button("Kustuta", Delete);
        delete.ForeColor = WorkshopUi.Danger;

        var actions = new FlowLayoutPanel
        {
            AutoSize = true, Dock = DockStyle.Right, WrapContents = false, Margin = Padding.Empty,
            Padding = new Padding(0, 7, 0, 0)
        };
        actions.Controls.AddRange([add, edit, delete]);

        var heading = WorkshopUi.Label(title, 14, FontStyle.Bold);
        heading.AutoSize = false;
        heading.Dock = DockStyle.Fill;
        heading.TextAlign = ContentAlignment.MiddleLeft;
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 50 };
        toolbar.Controls.Add(heading);
        toolbar.Controls.Add(actions);

        empty = WorkshopUi.Label(emptyText);
        empty.BackColor = Color.White;
        empty.ForeColor = WorkshopUi.Muted;
        empty.Location = new Point(9, 53);
        empty.TabStop = false;
        var gridArea = new Panel { Dock = DockStyle.Fill };
        gridArea.Controls.Add(grid);
        gridArea.Controls.Add(empty);
        empty.BringToFront();

        Controls.Add(gridArea);
        Controls.Add(toolbar);
        grid.SelectionChanged += (_, _) => UpdateActions();
        grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                Edit();
        };
        UpdateActions();
    }

    internal void SetCanAdd(bool enabled) => add.Enabled = enabled;

    internal void Bind(List<T> rows)
    {
        grid.DataSource = rows;
        empty.Visible = rows.Count == 0;
        UpdateActions();
    }

    private T? Current => grid.CurrentRow?.DataBoundItem as T;

    private void UpdateActions()
    {
        edit.Enabled = delete.Enabled = Current is not null;
    }

    private void Edit()
    {
        if (Current is { } item)
            onEdit(item);
    }

    private void Delete()
    {
        if (Current is { } item)
            onDelete(item);
    }
}
