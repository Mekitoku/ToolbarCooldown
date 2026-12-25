using System;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Graphics;
using Sandbox.Graphics.GUI;
using VRageMath;
using VRageRender;

namespace ToolbarCooldown
{
    /// <summary>Draws the circles on top of the toolbar slots. It is a child of the toolbar of the HUD.</summary>
    public class CooldownOverlay : MyGuiControlBase
    {
        private const string TextureName = "ToolbarCooldownCircle";

        // The top part of a slot shows the number of the slot, like in the game it stays free.
        private const float HeaderShare = 22f / 87f;

        // A device reset (for example a changed resolution) removes the texture without a notice.
        // Creating a texture that exists does nothing, so this is repeated from time to time.
        private const int TextureRefreshInterval = 300;

        private static byte[] _textureData;

        private readonly MyGuiControlToolbar _toolbar;
        private readonly Action<Exception> _onError;
        private readonly float[] _progress;
        private int _textureCountdown;

        public CooldownOverlay(MyGuiControlToolbar toolbar, int slots, Action<Exception> onError)
            : base(size: Vector2.Zero, isActiveControl: false)
        {
            _toolbar = toolbar;
            _onError = onError;
            _progress = new float[slots];
            ResetProgress();
        }

        public void SetProgress(int slot, float progress)
        {
            _progress[slot] = progress;
        }

        public void ResetProgress()
        {
            for (int i = 0; i < _progress.Length; i++)
                _progress[i] = CooldownReader.Ready;
        }

        public override bool CheckMouseOver(bool use_IsMouseOverAll = true)
        {
            return false;
        }

        public override void Draw(float transitionAlpha, float backgroundTransitionAlpha)
        {
            try
            {
                DrawCircles(transitionAlpha);
            }
            catch (Exception e)
            {
                ResetProgress();
                _onError(e);
            }
        }

        private void DrawCircles(float transitionAlpha)
        {
            MyGuiControlGrid grid = _toolbar.ToolbarGrid;
            if (grid == null || !grid.Visible)
                return;

            int count = Math.Min(_progress.Length, grid.ColumnsCount);
            bool textureChecked = false;
            for (int slot = 0; slot < count; slot++)
            {
                if (_progress[slot] >= CooldownReader.Ready)
                    continue;

                if (!textureChecked)
                {
                    EnsureTexture();
                    textureChecked = true;
                }
                DrawCircle(grid, slot, transitionAlpha);
            }

            // The next reload starts with a check of the texture.
            if (!textureChecked)
                _textureCountdown = 0;
        }

        private void DrawCircle(MyGuiControlGrid grid, int slot, float transitionAlpha)
        {
            Vector2 position = MyGuiManager.GetScreenCoordinateFromNormalizedCoordinate(grid.GetDrawPositionTopLeft(slot, 0));
            Vector2 size = MyGuiManager.GetScreenSizeFromNormalizedSize(grid.ItemSize);

            float header = size.Y * HeaderShare;
            float diameter = Math.Min(size.X, size.Y - header);
            var destination = new RectangleF(
                (float)Math.Round(position.X + (size.X - diameter) / 2f),
                (float)Math.Round(position.Y + header + (size.Y - header - diameter) / 2f),
                (float)Math.Round(diameter), (float)Math.Round(diameter));

            int step = CircleTexture.GetStep(_progress[slot]);
            var source = new Rectangle(
                step % CircleTexture.Columns * CircleTexture.CellSize,
                step / CircleTexture.Columns * CircleTexture.CellSize,
                CircleTexture.CellSize, CircleTexture.CellSize);

            MyRenderProxy.DrawSprite(TextureName, ref destination, source, Color.White * transitionAlpha,
                0f, ignoreBounds: false, waitTillLoaded: false);
        }

        private void EnsureTexture()
        {
            if (--_textureCountdown > 0)
                return;

            _textureCountdown = TextureRefreshInterval;
            if (_textureData == null)
                _textureData = CircleTexture.Create();

            // Without mipmaps: together with data the renderer expects all mip levels in the array.
            // With only the first one it reads behind the end of the array and the game crashes.
            MyRenderProxy.CreateGeneratedTexture(TextureName, CircleTexture.Width, CircleTexture.Height,
                data: _textureData, generateMipmaps: false);
        }
    }
}
