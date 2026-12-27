using System;
using System.Reflection;
using Sandbox.Game.Gui;
using Sandbox.Game.Screens.Helpers;
using VRage.Plugins;
using VRage.Utils;

namespace ToolbarCooldown
{
    /// <summary>
    /// Shows the reload time of weapons, weapon groups and jump drives as a circle in the toolbar.
    /// It only reads values and draws, it never changes blocks.
    /// </summary>
    public class Plugin : IPlugin
    {
        private const int MaxSlots = 16;

        private FieldInfo _toolbarField;
        private bool _disabled;
        private MyGuiControlToolbar _toolbar;
        private CooldownOverlay _overlay;
        private CooldownReader _reader;

        public void Init(object gameInstance)
        {
            try
            {
                _toolbarField = typeof(MyGuiScreenHudSpace).GetField("m_toolbarControl",
                    BindingFlags.Instance | BindingFlags.NonPublic) ??
                    throw new MissingFieldException(nameof(MyGuiScreenHudSpace), "m_toolbarControl");
                Log("Loaded");
            }
            catch (Exception e)
            {
                Disable(e);
            }
        }

        public void Update()
        {
            if (_disabled)
                return;

            try
            {
                MyGuiScreenHudSpace hud = MyGuiScreenHudSpace.Static;
                var toolbar = hud == null ? null : _toolbarField.GetValue(hud) as MyGuiControlToolbar;
                if (!ReferenceEquals(toolbar, _toolbar))
                    Attach(toolbar);

                if (_overlay != null)
                    UpdateSlots();
            }
            catch (Exception e)
            {
                Disable(e);
            }
        }

        public void Dispose()
        {
            Attach(null);
        }

        /// <summary>The game creates a new toolbar with every new HUD.</summary>
        private void Attach(MyGuiControlToolbar toolbar)
        {
            if (_overlay != null)
                _toolbar.Elements.Remove(_overlay);

            _toolbar = toolbar;
            _overlay = null;
            // The old one still knows the blocks of the last world.
            _reader = null;
            if (toolbar == null)
                return;

            _reader = new CooldownReader(MaxSlots);
            _overlay = new CooldownOverlay(toolbar, MaxSlots, Disable);
            toolbar.Elements.Add(_overlay);
        }

        private void UpdateSlots()
        {
            _overlay.ResetProgress();
            MyToolbar shown = _toolbar.ShownToolbar;
            var grid = _toolbar.ToolbarGrid;
            if (shown == null || grid == null || !_toolbar.Visible)
                return;

            int count = Math.Min(MaxSlots, Math.Min(shown.SlotCount, grid.ColumnsCount));
            for (int slot = 0; slot < count; slot++)
            {
                MyToolbarItem item = shown.GetSlotItem(slot);
                float progress = _reader.GetProgress(slot, item != null && item.Enabled ? item : null);
                if (progress >= CooldownReader.Ready)
                    continue;

                _overlay.SetProgress(slot, progress);

                // Replaces the dark bar of the game, which sets it again with every change.
                var gridItem = grid.TryGetItemAt(slot);
                if (gridItem != null)
                    gridItem.VerticalOverlayFill = 0f;
            }
        }

        /// <summary>Turns the plugin off instead of crashing the game, for example after a game update.</summary>
        private void Disable(Exception e)
        {
            _disabled = true;
            _overlay?.ResetProgress();
            _reader = null;
            Log("Disabled because of an error: " + e);
        }

        private static void Log(string text)
        {
            MyLog.Default?.WriteLineAndConsole("[ToolbarCooldown] " + text);
        }
    }
}
