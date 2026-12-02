namespace FarmGame.Core.States;

/// <summary>
/// MVP 9: mode lihat tas (tombol B). Dunia tetap tergambar di belakang, jam berhenti.
/// Pilih slot (klik / arah / 1..9), X makan atau periksa barang, B/Esc keluar.
/// Mouse: tahan klik di barang lalu seret ke slot lain (tas atau toolbar di bawah) untuk menyusun.
/// Barang tetap di slot asalnya selama diseret; baru pindah saat dilepas, jadi tidak ada yang bisa hilang.
/// </summary>
public class BackpackState : GameState
{
    private readonly BackpackMenu _menu;
    private int _hover = -1;

    private const int DragThresholdPixels = 5;   // geser sedikit saat klik = tetap dianggap klik
    private int _pressedSlot = -1;
    private Point _pressedAt;
    private bool _dragging;

    /// <summary>Slot yang sedang diseret, atau -1.</summary>
    private int DragFrom => _dragging ? _pressedSlot : -1;

    public BackpackState(Game game) : base(game)
    {
        _menu = new BackpackMenu(game.Assets);
    }

    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
    }

    public override void Update(float deltaSeconds)
    {
        InputManager input = Game.Input;
        Inventory inventory = Game.Player.Inventory;
        Game.Toasts.Update(deltaSeconds);

        _hover = SlotUnderMouse(input.MousePosition, inventory.Capacity);

        // Keluar
        if (input.WasPressed(Keys.B) || input.WasPressed(Keys.Escape) || input.MenuClosePressed)
        {
            Game.PlaySound("ui_close");
            Game.ChangeState(new PlayingState(Game));
            return;
        }

        if (HandleDrag(input, inventory))
            return;

        // Pilih slot: klik, arah, roda mouse, angka 1..9 & 0
        if (input.MouseDownPressed(MouseButtons.Left) && _hover >= 0)
        {
            inventory.Select(_hover);
            Game.PlaySound("select");
            _pressedSlot = inventory.GetSlot(_hover) != null ? _hover : -1;   // mungkin awal seretan
            _pressedAt = input.MousePosition;
            return;
        }
        if (input.MenuUpPressed) inventory.SelectNext(-1);
        if (input.MenuDownPressed) inventory.SelectNext(1);
        if (input.WheelDirection != 0) inventory.SelectNext(Math.Sign(input.WheelDirection));

        for (int i = 0; i < inventory.Capacity; i++)
        {
            Keys key = i switch
            {
                9 => Keys.D0,
                < 9 => Keys.D1 + i,
                _ => Keys.None,
            };
            if (key != Keys.None && input.WasPressed(key))
            {
                inventory.Select(i);
                Game.PlaySound("select");
                break;
            }
        }

        // X = periksa / makan (pakai logika Interact pemain; dunia di belakang tetap aman)
        if (input.InteractPressed || input.WasPressed(Keys.Enter))
        {
            Item? item = inventory.SelectedItem;
            if (item is Food food)
            {
                ActionResult result = food.Eat(Game.Player);
                if (result.Success)
                {
                    inventory.RemoveFromSlot(inventory.SelectedIndex, 1);
                    Game.PlaySound("eat");
                    Game.Toasts.Push(result.Message ?? $"+{food.EnergyRestore} energi", true);
                }
            }
            else if (item != null)
            {
                Game.Toasts.Push(item.Description, true);
            }
        }
    }

    /// <summary>Seret & lepas. True = mouse sedang dipakai menyeret (input lain diabaikan frame ini).</summary>
    private bool HandleDrag(InputManager input, Inventory inventory)
    {
        if (_pressedSlot < 0)
            return false;

        if (!_dragging && input.IsMouseHeld(MouseButtons.Left))
        {
            Point m = input.MousePosition;
            int dx = m.X - _pressedAt.X, dy = m.Y - _pressedAt.Y;
            _dragging = dx * dx + dy * dy > DragThresholdPixels * DragThresholdPixels;
        }

        if (input.IsMouseHeld(MouseButtons.Left))
            return _dragging;

        // Tombol dilepas: pindahkan kalau sedang menyeret ke slot lain
        int from = _pressedSlot;
        bool wasDragging = _dragging;
        _pressedSlot = -1;
        _dragging = false;
        if (!wasDragging)
            return false;

        if (_hover >= 0 && _hover != from)
        {
            inventory.MoveSlot(from, _hover);
            inventory.Select(_hover);
            Game.PlaySound("pop");
        }
        return true;
    }

    /// <summary>Slot tas di bawah mouse, atau slot toolbar (indeks sama dengan 12 slot pertama tas).</summary>
    private static int SlotUnderMouse(Point mouse, int capacity)
    {
        int slot = BackpackMenu.HitTest(mouse, capacity);
        if (slot >= 0)
            return slot;
        for (int i = 0; i < Hud.VisibleSlots(capacity); i++)
        {
            if (Hud.ToolbarSlotRect(i, capacity).Contains(mouse))
                return i;
        }
        return -1;
    }

    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g);
        _menu.Draw(g, Game.Player.Inventory, Game.Player.Inventory.SelectedIndex, _hover, DragFrom, Game.Input.MousePosition);
        Game.Toasts.Draw(g);
    }
}
