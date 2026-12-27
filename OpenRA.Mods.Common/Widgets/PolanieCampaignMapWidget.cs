#region Copyright & License Information
/*
 * Copyright (c) The OpenRA Developers and Contributors
 * This file is part of OpenRA, which is free software. It is made
 * available to you under the terms of the GNU General Public License
 * as published by the Free Software Foundation, either version 3 of
 * the License, or (at your option) any later version. For more
 * information, see COPYING.
 */
#endregion

using System;
using System.Numerics;
using OpenRA.FileFormats;
using OpenRA.Graphics;
using OpenRA.Primitives;
using OpenRA.Widgets;

namespace OpenRA.Mods.Common.Widgets
{
	public class PolanieCampaignMapWidget : Widget
	{
		public readonly string MapImage = "polanie|uibits/polanie-campaign-map.png";
		public readonly string HitImage = "polanie|uibits/polanie-prov-hit.png";
		public readonly string BordersImage = "polanie|uibits/polanie-prov-borders.png";
		public readonly string Font = "TinyBold";
		public readonly string TooltipTemplate = "SIMPLE_TOOLTIP";
		public readonly string TooltipContainer;

		public Func<int> GetSelectedProvince = () => 1;
		public Action<int> OnSelectProvince = _ => { };
		public Action<int> OnDoubleClickProvince = _ => { };
		public Func<int, string> GetProvinceTooltip = _ => null;

		readonly ModData modData;
		readonly Lazy<TooltipContainerWidget> tooltipContainer;
		readonly SpriteFont font;

		Sheet mapSheet;
		Sprite mapSprite;
		Sheet overlaySheet;
		Sprite overlaySprite;

		int hitW, hitH;
		byte[] hitIds;
		uint[] borderMasks;
		readonly int2[] centroids = new int2[26];
		bool loaded;

		int hoveredProvince;
		int lastOverlaySelected = -1;
		int lastOverlayHovered = -1;
		int lastClickProvince;
		long lastClickTime;

		[ObjectCreator.UseCtor]
		public PolanieCampaignMapWidget(ModData modData)
		{
			this.modData = modData;
			font = Game.Renderer.Fonts[Font];
			tooltipContainer = Exts.Lazy(() =>
				TooltipContainer != null ? Ui.Root.GetOrNull<TooltipContainerWidget>(TooltipContainer) : null);
		}

		protected PolanieCampaignMapWidget(PolanieCampaignMapWidget other)
			: base(other)
		{
			modData = other.modData;
			MapImage = other.MapImage;
			HitImage = other.HitImage;
			BordersImage = other.BordersImage;
			Font = other.Font;
			TooltipTemplate = other.TooltipTemplate;
			TooltipContainer = other.TooltipContainer;
			font = other.font;
			tooltipContainer = Exts.Lazy(() =>
				TooltipContainer != null ? Ui.Root.GetOrNull<TooltipContainerWidget>(TooltipContainer) : null);
		}

		public override PolanieCampaignMapWidget Clone() { return new PolanieCampaignMapWidget(this); }

		void EnsureLoaded()
		{
			if (loaded)
				return;

			loaded = true;
			var fs = modData.DefaultFileSystem;

			if (fs.Exists(MapImage))
			{
				using var stream = fs.Open(MapImage);
				var png = new Png(stream);
				var sw = Exts.NextPowerOf2(png.Width);
				var sh = Exts.NextPowerOf2(png.Height);
				mapSheet = new Sheet(SheetType.BGRA, new Size(sw, sh));
				var dest = mapSheet.GetData();
				var stride = png.PixelStride;
				for (var y = 0; y < png.Height; y++)
				{
					var srcRow = y * png.Width * stride;
					var dstRow = y * sw * 4;
					for (var x = 0; x < png.Width; x++)
					{
						var s = srcRow + x * stride;
						var d = dstRow + x * 4;
						dest[d] = png.Data[s + 2];
						dest[d + 1] = png.Data[s + 1];
						dest[d + 2] = png.Data[s];
						dest[d + 3] = stride >= 4 ? png.Data[s + 3] : (byte)255;
					}
				}

				mapSheet.CommitBufferedData();
				mapSprite = new Sprite(mapSheet, new Rectangle(0, 0, png.Width, png.Height), TextureChannel.RGBA);
			}

			if (fs.Exists(HitImage))
			{
				using var stream = fs.Open(HitImage);
				var png = new Png(stream);
				hitW = png.Width;
				hitH = png.Height;
				hitIds = new byte[hitW * hitH];
				var stride = png.PixelStride;
				var sumX = new long[26];
				var sumY = new long[26];
				var count = new int[26];

				for (var y = 0; y < hitH; y++)
				{
					for (var x = 0; x < hitW; x++)
					{
						var p = png.Data[(y * hitW + x) * stride];
						if (p >= 1 && p <= 25)
						{
							hitIds[y * hitW + x] = p;
							sumX[p] += x;
							sumY[p] += y;
							count[p]++;
						}
					}
				}

				for (var i = 1; i <= 25; i++)
				{
					if (count[i] > 0)
						centroids[i] = new int2((int)(sumX[i] / count[i]), (int)(sumY[i] / count[i]));
				}
			}

			if (fs.Exists(BordersImage) && hitW > 0 && hitH > 0)
			{
				using var stream = fs.Open(BordersImage);
				var png = new Png(stream);
				borderMasks = new uint[hitW * hitH];
				var stride = png.PixelStride;
				for (var y = 0; y < Math.Min(hitH, png.Height); y++)
				{
					for (var x = 0; x < Math.Min(hitW, png.Width); x++)
					{
						var off = (y * png.Width + x) * stride;
						var r = png.Data[off];
						var g = png.Data[off + 1];
						var b = png.Data[off + 2];
						var a = stride >= 4 ? png.Data[off + 3] : (byte)0;
						borderMasks[y * hitW + x] = (uint)(r | (g << 8) | (b << 16) | (a << 24));
					}
				}

				var ow = Exts.NextPowerOf2(hitW);
				var oh = Exts.NextPowerOf2(hitH);
				overlaySheet = new Sheet(SheetType.BGRA, new Size(ow, oh));
				overlaySprite = new Sprite(overlaySheet, new Rectangle(0, 0, hitW, hitH), TextureChannel.RGBA);
			}
		}

		void UpdateOverlay(int selected, int hovered)
		{
			if (overlaySheet == null || hitIds == null || borderMasks == null)
				return;

			if (selected == lastOverlaySelected && hovered == lastOverlayHovered)
				return;

			lastOverlaySelected = selected;
			lastOverlayHovered = hovered;

			var data = overlaySheet.GetData();
			var strideW = overlaySheet.Size.Width;
			var selBit = selected >= 1 && selected <= 25 ? 1u << (selected - 1) : 0u;
			var hovBit = hovered >= 1 && hovered <= 25 ? 1u << (hovered - 1) : 0u;

			for (var y = 0; y < hitH; y++)
			{
				for (var x = 0; x < hitW; x++)
				{
					var i = y * hitW + x;
					var mask = borderMasks[i];
					var id = hitIds[i];
					var o = (y * strideW + x) * 4;

					if (selBit != 0 && (mask & selBit) != 0)
					{
						// Bright golden-white border on selected province (BGRA)
						data[o] = 110;
						data[o + 1] = 232;
						data[o + 2] = 255;
						data[o + 3] = 255;
					}
					else if (hovBit != 0 && (mask & hovBit) != 0)
					{
						// Crisp warm ivory highlight border on hovered province
						data[o] = 210;
						data[o + 1] = 248;
						data[o + 2] = 255;
						data[o + 3] = 255;
					}
					else if (selected >= 1 && id == selected)
					{
						// Soft translucent warm golden fill inside selected province (premultiplied BGRA!)
						data[o] = 12;
						data[o + 1] = 50;
						data[o + 2] = 64;
						data[o + 3] = 64;
					}
					else if (hovered >= 1 && id == hovered)
					{
						// Gentle translucent ivory highlight inside hovered province (premultiplied BGRA!)
						data[o] = 44;
						data[o + 1] = 54;
						data[o + 2] = 56;
						data[o + 3] = 56;
					}
					else
					{
						data[o] = 0;
						data[o + 1] = 0;
						data[o + 2] = 0;
						data[o + 3] = 0;
					}
				}
			}

			overlaySheet.CommitBufferedData();
		}

		int ProvinceAt(int2 screenPos)
		{
			if (hitIds == null || hitW <= 0 || hitH <= 0)
				return 0;

			var rb = RenderBounds;
			if (!rb.Contains(screenPos) || rb.Width <= 0 || rb.Height <= 0)
				return 0;

			var mx = (screenPos.X - rb.X) * hitW / rb.Width;
			var my = (screenPos.Y - rb.Y) * hitH / rb.Height;
			if (mx < 0 || mx >= hitW || my < 0 || my >= hitH)
				return 0;

			var id = hitIds[my * hitW + mx];
			if (id >= 1 && id <= 25)
				return id;

			// Also allow clicking directly on a province's border line
			if (borderMasks != null)
			{
				var mask = borderMasks[my * hitW + mx];
				for (var i = 0; i < 25; i++)
					if ((mask & (1u << i)) != 0)
						return i + 1;
			}

			return 0;
		}

		public override void Draw()
		{
			EnsureLoaded();

			var rb = RenderBounds;
			var selected = GetSelectedProvince?.Invoke() ?? 0;

			if (mapSprite != null)
			{
				var sx = rb.Width / mapSprite.Size.X;
				var sy = rb.Height / mapSprite.Size.Y;
				Game.Renderer.RgbaSpriteRenderer.DrawSprite(
					mapSprite,
					new Vector3(rb.X, rb.Y, 0),
					new Vector3(sx, sy, 1));
			}

			UpdateOverlay(selected, hoveredProvince);
			if (overlaySprite != null)
			{
				var sx = rb.Width / overlaySprite.Size.X;
				var sy = rb.Height / overlaySprite.Size.Y;
				Game.Renderer.RgbaSpriteRenderer.DrawSprite(
					overlaySprite,
					new Vector3(rb.X, rb.Y, 0),
					new Vector3(sx, sy, 1));
			}

			// Draw subtle province numbers 1..25 for quick selection
			if (hitW > 0 && hitH > 0)
			{
				for (var p = 1; p <= 25; p++)
				{
					var c = centroids[p];
					if (c.X == 0 && c.Y == 0)
						continue;

					var label = p.ToStringInvariant();
					var textSize = font.Measure(label);
					var px = rb.X + c.X * rb.Width / hitW - textSize.X / 2;
					var py = rb.Y + c.Y * rb.Height / hitH - textSize.Y / 2;

					var isSel = p == selected;
					var isHov = p == hoveredProvince;
					var fg = isSel ? Color.FromArgb(255, 255, 236, 110)
						: isHov ? Color.White
						: Color.FromArgb(225, 245, 240, 224);

					font.DrawTextWithContrast(label, new Vector2(px, py), fg, Color.FromArgb(210, 12, 8, 4), 1);
				}
			}

			// Clean brass inner frame
			Game.Renderer.RgbaColorRenderer.DrawRect(
				new Vector3(rb.X, rb.Y, 0),
				new Vector3(rb.Right, rb.Bottom, 0),
				1f,
				Color.FromArgb(255, 198, 152, 74));
		}

		public override bool HandleMouseInput(MouseInput mi)
		{
			EnsureLoaded();

			if (!RenderBounds.Contains(mi.Location))
			{
				if (hoveredProvince != 0)
				{
					hoveredProvince = 0;
					tooltipContainer.Value?.RemoveTooltip();
				}

				return false;
			}

			var prov = ProvinceAt(mi.Location);
			if (prov != hoveredProvince)
			{
				hoveredProvince = prov;
				if (prov > 0 && tooltipContainer.Value != null)
				{
					var tip = GetProvinceTooltip?.Invoke(prov);
					if (!string.IsNullOrEmpty(tip))
						tooltipContainer.Value.SetTooltip(TooltipTemplate, new WidgetArgs { { "getText", () => tip } });
					else
						tooltipContainer.Value.RemoveTooltip();
				}
				else
					tooltipContainer.Value?.RemoveTooltip();
			}

			if (mi.Event == MouseInputEvent.Down && mi.Button == MouseButton.Left && prov > 0)
			{
				Game.Sound.PlayNotification(modData.DefaultRules, null, "Sounds", ChromeMetrics.Get<string>("ClickSound"), null);
				OnSelectProvince?.Invoke(prov);

				var now = Game.RunTime;
				if (prov == lastClickProvince && now - lastClickTime <= 400)
				{
					lastClickProvince = 0;
					OnDoubleClickProvince?.Invoke(prov);
				}
				else
				{
					lastClickProvince = prov;
					lastClickTime = now;
				}
			}

			return true;
		}

		public override void MouseExited()
		{
			hoveredProvince = 0;
			tooltipContainer.Value?.RemoveTooltip();
		}

		public override void Removed()
		{
			mapSheet?.Dispose();
			mapSheet = null;
			overlaySheet?.Dispose();
			overlaySheet = null;
			base.Removed();
		}
	}
}
