namespace RentCar.WinForms.Controls;

/// <summary>Flat, modern DataGridView with pill columns and an empty state.</summary>
public class ModernGrid : DataGridView
{
    public string EmptyText { get; set; } = "Nothing to show yet";

    public ModernGrid()
    {
        DoubleBuffered = true;
        AutoGenerateColumns = false;
        AllowUserToAddRows = false;
        AllowUserToDeleteRows = false;
        AllowUserToResizeRows = false;
        AllowUserToResizeColumns = false;
        ReadOnly = true;
        MultiSelect = false;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        RowHeadersVisible = false;
        BorderStyle = BorderStyle.None;
        BackgroundColor = Color.White;
        GridColor = Color.FromArgb(238, 243, 249);
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        EnableHeadersVisualStyles = false;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        ColumnHeadersHeight = 44;
        RowTemplate.Height = 50;
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        ScrollBars = ScrollBars.Vertical;
        Dock = DockStyle.Fill;

        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(246, 249, 252), ForeColor = Theme.Muted,
            SelectionBackColor = Color.FromArgb(246, 249, 252), SelectionForeColor = Theme.Muted,
            Font = Theme.Font(8.75f, FontStyle.Bold), Padding = new Padding(12, 0, 0, 0),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.White, ForeColor = Theme.Text, Font = Theme.Font(10f),
            SelectionBackColor = Color.FromArgb(232, 245, 252), SelectionForeColor = Theme.Text,
            Padding = new Padding(12, 0, 4, 0), Alignment = DataGridViewContentAlignment.MiddleLeft
        };
    }

    public DataGridViewTextBoxColumn AddText(string property, string header, float weight = 100,
        string? format = null, bool alignRight = false)
    {
        var col = new DataGridViewTextBoxColumn
        {
            DataPropertyName = property, HeaderText = header, Name = property, FillWeight = weight,
            MinimumWidth = 50, SortMode = DataGridViewColumnSortMode.NotSortable
        };
        if (format != null) col.DefaultCellStyle.Format = format;
        if (alignRight)
        {
            col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        Columns.Add(col);
        return col;
    }

    public DataGridViewTextBoxColumn AddMoney(string property, string header, float weight = 90) =>
        AddText(property, header, weight, "#,##0.## '" + AppSettings.Current.Currency + "'", true);

    /// <summary>Column drawn as a coloured pill (colour from <see cref="Theme.PillColor"/>).</summary>
    public DataGridViewTextBoxColumn AddPill(string property, string header, float weight = 80)
    {
        var col = AddText(property, header, weight);
        col.Tag = "pill";
        return col;
    }

    public T? Selected<T>() where T : class => CurrentRow?.DataBoundItem as T;

    public void Bind<T>(IEnumerable<T> items)
    {
        DataSource = null;
        DataSource = items.ToList();
        if (Rows.Count > 0) { ClearSelection(); Rows[0].Selected = true; CurrentCell = Rows[0].Cells[0]; }
    }

    protected override void OnCellPainting(DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && Columns[e.ColumnIndex].Tag as string == "pill")
        {
            e.PaintBackground(e.ClipBounds, true);
            var text = e.FormattedValue?.ToString() ?? "";
            if (text.Length > 0)
            {
                var w = TextRenderer.MeasureText(text, Theme.Font(8.5f, FontStyle.Bold)).Width + 26;
                var pill = new Rectangle(e.CellBounds.X + 12, e.CellBounds.Y + (e.CellBounds.Height - 26) / 2,
                    Math.Min(w, e.CellBounds.Width - 16), 26);
                Theme.DrawPill(e.Graphics!, pill, text, Theme.PillColor(text));
            }
            e.Paint(e.ClipBounds, DataGridViewPaintParts.Border);
            e.Handled = true;
            return;
        }
        base.OnCellPainting(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Rows.Count == 0)
            TextRenderer.DrawText(e.Graphics, EmptyText, Theme.Font(10.5f),
                new Rectangle(0, ColumnHeadersHeight, Width, Math.Max(40, Height - ColumnHeadersHeight)),
                Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
