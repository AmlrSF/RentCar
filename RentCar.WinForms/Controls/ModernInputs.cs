using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace RentCar.WinForms.Controls;

/// <summary>Item for ModernSelect: shown text + any value (enum, int, object).</summary>
public sealed class Option
{
    public string Text { get; }
    public object? Value { get; }
    public Option(string text, object? value = null) { Text = text; Value = value; }
    public override string ToString() => Text;
}

public class ModernTextBox : InputChrome
{
    public TextBox Box { get; } = new() { BorderStyle = BorderStyle.None, Font = Theme.Font(10.5f) };

    public ModernTextBox() => Attach(Box);

    public string Placeholder { get => Box.PlaceholderText; set => Box.PlaceholderText = value; }
    public bool Password { get => Box.UseSystemPasswordChar; set => Box.UseSystemPasswordChar = value; }
    public bool ReadOnly { get => Box.ReadOnly; set => Box.ReadOnly = value; }

    public bool Multiline
    {
        get => Box.Multiline;
        set { Box.Multiline = value; Box.AcceptsReturn = value; Box.ScrollBars = value ? ScrollBars.Vertical : ScrollBars.None; PositionInner(); }
    }

    [AllowNull]
    public override string Text { get => Box.Text; set => Box.Text = value ?? ""; }

    public new event EventHandler? TextChanged { add => Box.TextChanged += value; remove => Box.TextChanged -= value; }
    public new bool Focus() => Box.Focus();
}

public class ModernSelect : InputChrome
{
    bool suppress;
    public ComboBox Box { get; } = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Font = Theme.Font(10.5f)
    };

    public event EventHandler? SelectionChanged;

    public ModernSelect()
    {
        Attach(Box);
        Box.SelectedIndexChanged += (s, e) => { if (!suppress) SelectionChanged?.Invoke(this, e); };
    }

    public object? Value => (Box.SelectedItem as Option)?.Value;
    public int? IntValue => Value is int i ? i : null;
    public T? EnumValue<T>() where T : struct, Enum => Value is T t ? t : null;

    public void SetOptions(IEnumerable<Option> options, object? select = null)
    {
        suppress = true;
        try
        {
            Box.BeginUpdate();
            Box.Items.Clear();
            foreach (var o in options) Box.Items.Add(o);
            Box.EndUpdate();
            SelectValue(select);
        }
        finally { suppress = false; }
    }

    public void SelectValue(object? value)
    {
        var old = suppress; suppress = true;
        try
        {
            for (var i = 0; i < Box.Items.Count; i++)
                if (Equals((Box.Items[i] as Option)?.Value, value)) { Box.SelectedIndex = i; return; }
            Box.SelectedIndex = Box.Items.Count > 0 ? 0 : -1;
        }
        finally { suppress = old; }
    }

    /// <summary>Select built from an enum. Pass allLabel ("All") to add a leading "no filter" option.</summary>
    public static ModernSelect ForEnum<T>(string? allLabel = null, T? selected = null) where T : struct, Enum
    {
        var s = new ModernSelect();
        var opts = new List<Option>();
        if (allLabel != null) opts.Add(new Option(allLabel, null));
        foreach (var v in Enum.GetValues<T>()) opts.Add(new Option(((Enum)v).ToText(), v));
        s.SetOptions(opts, selected.HasValue ? (object?)selected.Value : null);
        return s;
    }
}

public class ModernDate : InputChrome
{
    public DateTimePicker Picker { get; } = new()
    {
        Format = DateTimePickerFormat.Custom, CustomFormat = "dd MMM yyyy", Font = Theme.Font(10.5f)
    };

    public event EventHandler? ValueChanged { add => Picker.ValueChanged += value; remove => Picker.ValueChanged -= value; }

    /// <param name="nullable">Shows a checkbox; unchecked means "no date".</param>
    public ModernDate(bool nullable = false)
    {
        Picker.ShowCheckBox = nullable;
        Attach(Picker);
        if (nullable) Picker.Checked = false;
    }

    public DateTime Date => Picker.Value.Date;

    public DateTime? Value
    {
        get => Picker.ShowCheckBox && !Picker.Checked ? null : Picker.Value.Date;
        set
        {
            if (value is DateTime d)
            {
                var min = Picker.MinDate; var max = Picker.MaxDate;
                Picker.Value = d < min ? min : d > max ? max : d;
                if (Picker.ShowCheckBox) Picker.Checked = true;
            }
            else if (Picker.ShowCheckBox) Picker.Checked = false;
        }
    }
}

public class ModernNumber : InputChrome
{
    public NumericUpDown Box { get; } = new()
    {
        BorderStyle = BorderStyle.None, Font = Theme.Font(10.5f), ThousandsSeparator = true,
        Minimum = 0, Maximum = 1_000_000_000, TextAlign = HorizontalAlignment.Left
    };

    public event EventHandler? ValueChanged { add => Box.ValueChanged += value; remove => Box.ValueChanged -= value; }

    public ModernNumber(int decimals = 0) { Box.DecimalPlaces = decimals; Attach(Box); }

    public decimal Minimum { get => Box.Minimum; set => Box.Minimum = value; }
    public decimal Maximum { get => Box.Maximum; set => Box.Maximum = value; }

    /// <summary>Reads what is typed even if the box has not lost focus yet.</summary>
    public decimal Value
    {
        get => decimal.TryParse(Box.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var v)
            ? Math.Clamp(v, Box.Minimum, Box.Maximum) : Box.Value;
        set => Box.Value = Math.Clamp(value, Box.Minimum, Box.Maximum);
    }

    public int IntValue => (int)Value;
}
