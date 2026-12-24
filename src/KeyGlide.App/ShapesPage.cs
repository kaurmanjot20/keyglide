using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using KeyGlide.Core;
using Shape = KeyGlide.Core.Shape;
using Shape_ = System.Windows.Shapes.Shape;

namespace KeyGlide.App;

/// <summary>Teach drawings and choose what each one does.</summary>
public sealed class ShapesPage : StackPanel
{
    private const int SamplesNeeded = 3;

    private readonly SettingsStore _store;
    private readonly Engine _engine;
    private readonly Button _add = new() { Content = "Draw your own" };
    // Index 0 is the prompt; choosing a letter adds it and returns to the prompt.
    private readonly ComboBox _letters = new()
    {
        Width = 150, Margin = new Thickness(12, 0, 0, 0), SelectedIndex = 0,
        ItemsSource = Letters.Names.Select(n => $"Letter {n}").Prepend("Add a letter").ToArray(),
    };
    private readonly StackPanel _adding = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 18) };
    private readonly ContentControl _teaching = new() { Focusable = false };
    private readonly StackPanel _list = new();
    private readonly TextBlock _note = Theme.Text("", "Caption");
    private readonly List<IReadOnlyList<PadPoint>> _samples = [];

    public ShapesPage(SettingsStore store, Engine engine)
    {
        (_store, _engine) = (store, engine);

        Children.Add(Theme.Text("Shapes", "Title"));
        var help = Theme.Text("Hold your key, draw in the middle of the pad in one stroke, then lift.", "Caption");
        help.Margin = new Thickness(0, 0, 0, 14);
        Children.Add(help);
        _adding.Children.Add(_add);
        _adding.Children.Add(_letters);
        Children.Add(_adding);
        Children.Add(_teaching);
        Children.Add(_list);
        Children.Add(_note);

        _add.Click += (_, _) => Start();
        _letters.SelectionChanged += (_, _) =>
        {
            if (_letters.SelectedIndex <= 0) return;
            var name = Letters.Names[_letters.SelectedIndex - 1];
            _letters.SelectedIndex = 0;
            AddShape(Letters.Samples(name));
        };
        IsVisibleChanged += (_, _) => { if (!IsVisible) Stop(); else ShowList(); };
        ShowList();
    }

    public void Stop()
    {
        _engine.Teach = null;
        _teaching.Content = null;
        _adding.Visibility = Visibility.Visible;
    }

    private void Start()
    {
        if (_engine.MouseMode)
        {
            _note.Text = "Drawing needs a precision touchpad with mouse mode off.";
            return;
        }
        _samples.Clear();
        _note.Text = "";
        _adding.Visibility = Visibility.Collapsed;
        _engine.Teach = Learn;
        ShowTeaching("");
    }

    private void ShowTeaching(string problem)
    {
        var cancel = new Button { Content = "Cancel", VerticalAlignment = VerticalAlignment.Center };
        cancel.Click += (_, _) => Stop();
        var title = $"Draw your shape ({_samples.Count + 1} of {SamplesNeeded})";
        var rows = new List<UIElement> { Theme.Row(title, cancel, problem.Length > 0 ? problem : "Hold the key while you draw.") };
        if (_samples.Count > 0) rows.Add(Thumbnail(_samples[^1], 120, 80));
        _teaching.Content = Theme.Card([.. rows]);
    }

    private void Learn(IReadOnlyList<PadPoint> drawing)
    {
        if (_samples.Count > 0 && !ShapeRecognizer.Alike(_samples[0], drawing))
        {
            ShowTeaching("That looked different from the first one. Try again.");
            return;
        }
        _samples.Add(drawing);
        if (_samples.Count < SamplesNeeded)
        {
            ShowTeaching("");
            return;
        }

        Stop();
        AddShape([.. _samples]);
    }

    private void AddShape(IReadOnlyList<IReadOnlyList<PadPoint>> samples)
    {
        var like = _store.Config.Shapes.FirstOrDefault(s => s.Samples.Any(a => samples.Any(b => ShapeRecognizer.Alike(a, b))));
        var shape = new Shape(Guid.NewGuid().ToString("N"), null, new PadButton(ActionKind.Open), samples);
        _store.Update(_store.Config with { Shapes = [.. _store.Config.Shapes, shape] });
        _note.Text = like is null ? "" : $"This looks like your shape for \"{like.Action.Caption}\". Delete one, or they may not be recognised.";
        ShowList();
    }

    private void ShowList()
    {
        _list.Children.Clear();
        foreach (var shape in _store.Config.Shapes) _list.Children.Add(CardFor(shape.Id));
    }

    private Shape Find(string id) => _store.Config.Shapes.First(s => s.Id == id);

    private void Replace(Shape shape) =>
        _store.Update(_store.Config with { Shapes = [.. _store.Config.Shapes.Select(s => s.Id == shape.Id ? shape : s)] });

    private Border CardFor(string id)
    {
        var shape = Find(id);
        var action = new ActionPicker(_engine, shape.Action, value => Replace(Find(id) with { Action = value }));

        var scopes = new Dictionary<string, string> { [""] = "Works in all apps" };
        // Say "only": this is where the shape works, not what it opens.
        foreach (var layout in _store.Config.Layouts) scopes[layout.Id] = $"Only in {layout.Name}";
        var scope = new ComboBox
        {
            Width = 180, Margin = new Thickness(0, 8, 0, 0), ItemsSource = scopes,
            SelectedValuePath = "Key", DisplayMemberPath = "Value", SelectedValue = shape.Scope ?? "",
        };
        scope.SelectionChanged += (_, _) => Replace(Find(id) with { Scope = (string)scope.SelectedValue is { Length: > 0 } s ? s : null });

        var delete = new Button { Content = "Delete", Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Top };
        delete.Click += (_, _) =>
        {
            _store.Update(_store.Config with { Shapes = [.. _store.Config.Shapes.Where(s => s.Id != id)] });
            _note.Text = "";
            ShowList();
        };

        var top = new DockPanel();
        DockPanel.SetDock(delete, Dock.Right);
        var choices = new StackPanel { Children = { action.Choice, scope } };
        DockPanel.SetDock(choices, Dock.Right);
        top.Children.Add(delete);
        top.Children.Add(choices);
        var picture = Thumbnail(shape.Samples[0], 84, 60);
        picture.HorizontalAlignment = HorizontalAlignment.Left;
        top.Children.Add(picture);

        return Theme.Card(new StackPanel { Children = { top, action.Argument } });
    }

    // The drawing fitted into a box, with a dot where it starts.
    private static Canvas Thumbnail(IReadOnlyList<PadPoint> drawing, double width, double height)
    {
        var (left, top) = (drawing.Min(p => p.X), drawing.Min(p => p.Y));
        var (w, h) = (drawing.Max(p => p.X) - left, drawing.Max(p => p.Y) - top);
        var scale = Math.Min((width - 10) / Math.Max(w, 0.001), (height - 10) / Math.Max(h, 0.001));
        Point Place(PadPoint p) => new((p.X - left - w / 2) * scale + width / 2, (p.Y - top - h / 2) * scale + height / 2);

        var line = new Polyline { StrokeThickness = 2.5, StrokeLineJoin = PenLineJoin.Round, Points = [.. drawing.Select(Place)] };
        line.SetResourceReference(Shape_.StrokeProperty, "AccentFillColorDefaultBrush");
        var start = new Ellipse { Width = 7, Height = 7 };
        start.SetResourceReference(Shape_.FillProperty, "AccentFillColorDefaultBrush");
        var first = Place(drawing[0]);
        Canvas.SetLeft(start, first.X - 3.5);
        Canvas.SetTop(start, first.Y - 3.5);
        return new Canvas { Width = width, Height = height, Children = { line, start } };
    }
}
