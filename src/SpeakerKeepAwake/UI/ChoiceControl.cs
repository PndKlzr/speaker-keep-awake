using System.ComponentModel;

namespace SpeakerKeepAwake.UI;

/// <summary>Uma escolha entre opções; base do seletor segmentado e do seletor de caixa.</summary>
public abstract class ChoiceControl : Control
{
    private object[] _items = [];
    private int _selectedIndex = -1;

    protected ChoiceControl(ThemePalette theme)
    {
        Theme = theme;
        Cursor = Cursors.Hand;
        TabStop = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
    }

    public event EventHandler? SelectedIndexChanged;

    protected ThemePalette Theme { get; }

    public IReadOnlyList<object> Items => _items;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (value < -1 || value >= _items.Length || value == _selectedIndex) return;
            _selectedIndex = value;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem
    {
        get => _selectedIndex < 0 ? null : _items[_selectedIndex];
        set => SelectedIndex = value is null ? -1 : Array.IndexOf(_items, value);
    }

    /// <summary>Troca a lista sem avisar mudança; quem chama define a seleção depois.</summary>
    public void SetItems(IEnumerable<object> items)
    {
        _items = items.ToArray();
        _selectedIndex = -1;
        Invalidate();
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new ChoiceAccessibleObject(this);

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Left or Keys.Up && _selectedIndex > 0) SelectedIndex--;
        else if (e.KeyCode is Keys.Right or Keys.Down && _selectedIndex < _items.Length - 1) SelectedIndex++;
        base.OnKeyDown(e);
    }

    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    private sealed class ChoiceAccessibleObject(ChoiceControl owner) : ControlAccessibleObject(owner)
    {
        public override string? Value => owner.SelectedItem?.ToString();
        public override AccessibleRole Role => AccessibleRole.DropList;
    }
}
