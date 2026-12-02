namespace FarmGame.UI;

/// <summary>
/// Panel admin untuk presentasi (F9). Daftar tombol di sisi kanan layar, diklik dengan mouse.
/// Panel hanya tahu "daftar AdminCommand"; isi tiap tombol ada di kelas perintahnya masing-masing.
/// </summary>
public class AdminPanel
{
    private const int ButtonWidth = 240;
    private const int ButtonHeight = 26;
    private const int Gap = 4;
    private const int HeaderHeight = 30;
    private const int Margin = 10;

    private readonly Font _font = new("Segoe UI", 9.5f, FontStyle.Bold);
    private readonly Font _header = new("Segoe UI", 11f, FontStyle.Bold);

    private readonly List<AdminCommand> _commands = new()
    {
        new SkipHourCommand(),
        new NextDayCommand(),
        new PauseClockCommand(),
        new NextSeasonCommand(),
        new WaterAllCommand(),
        new GrowOneDayCommand(),
        new RipenAllCommand(),
        new FastGrowthCommand(),
        new SpawnPestCommand(),
        new InstantBiteCommand(),
        new AddGoldCommand(),
        new AddSeedsCommand(),
    };

    public bool IsOpen { get; private set; }

    public void Toggle() => IsOpen = !IsOpen;

    private static Rectangle PanelRect(int count) => new(
        GameConfig.ScreenWidth - ButtonWidth - Margin * 3,
        60,
        ButtonWidth + Margin * 2,
        HeaderHeight + count * (ButtonHeight + Gap) + Margin);

    private static Rectangle ButtonRect(Rectangle panel, int index) => new(
        panel.X + Margin,
        panel.Y + HeaderHeight + index * (ButtonHeight + Gap),
        ButtonWidth,
        ButtonHeight);

    /// <summary>Klik kiri. True kalau klik mengenai panel (jadi tidak ikut memakai alat).</summary>
    public bool HandleClick(Game game, Point mouse)
    {
        Rectangle panel = PanelRect(_commands.Count);
        if (!IsOpen || !panel.Contains(mouse))
            return false;

        for (int i = 0; i < _commands.Count; i++)
        {
            if (!ButtonRect(panel, i).Contains(mouse))
                continue;

            string message = _commands[i].Execute(game);   // polimorfisme: tombol apa pun, cara panggilnya sama
            game.Toasts.Push("Admin: " + message, true);
            game.PlaySound("select");
            break;
        }
        return true;
    }

    public void Draw(Graphics g, Game game, Point mouse)
    {
        if (!IsOpen)
            return;

        Rectangle panel = PanelRect(_commands.Count);
        using SolidBrush back = new(Color.FromArgb(225, 25, 25, 35));
        using Pen border = new(Color.FromArgb(255, 200, 80), 2);
        g.FillRectangle(back, panel);
        g.DrawRectangle(border, panel);
        g.DrawString("ADMIN  (F9 = tutup)", _header, Brushes.Gold, panel.X + Margin, panel.Y + 6);

        using SolidBrush button = new(Color.FromArgb(70, 75, 95));
        using SolidBrush hover = new(Color.FromArgb(105, 115, 150));
        using SolidBrush on = new(Color.FromArgb(60, 150, 80));
        for (int i = 0; i < _commands.Count; i++)
        {
            AdminCommand command = _commands[i];
            Rectangle rect = ButtonRect(panel, i);
            bool? isOn = command.IsOn(game);

            Brush fill = isOn == true ? on : rect.Contains(mouse) ? hover : button;
            g.FillRectangle(fill, rect);

            string label = isOn == null ? command.Label : $"{command.Label}: {(isOn.Value ? "NYALA" : "mati")}";
            g.DrawString(label, _font, Brushes.White, rect.X + 8, rect.Y + 5);
        }
    }
}
