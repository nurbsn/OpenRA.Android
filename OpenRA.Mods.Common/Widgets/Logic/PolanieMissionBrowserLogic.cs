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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using OpenRA.Graphics;
using OpenRA.Mods.Common.Traits;
using OpenRA.Network;
using OpenRA.Primitives;
using OpenRA.Traits;
using OpenRA.Widgets;

namespace OpenRA.Mods.Common.Widgets.Logic
{
	public class PolanieMissionBrowserLogic : ChromeLogic
	{
		enum CampaignTab { PowrotMirka, Fornalski, Slowianie }

		static readonly Dictionary<int, (string Name, Color Color)> ProvinceTribes = new()
		{
			{ 1, ("Polanie", Color.FromArgb(255, 232, 82, 72)) },
			{ 2, ("Wieleci", Color.FromArgb(255, 246, 218, 74)) },
			{ 3, ("Wiślanie", Color.FromArgb(255, 190, 194, 204)) },
			{ 4, ("Mazowszanie", Color.FromArgb(255, 96, 152, 255)) },
			{ 5, ("Mazowszanie", Color.FromArgb(255, 96, 152, 255)) },
			{ 6, ("Wiślanie", Color.FromArgb(255, 190, 194, 204)) },
			{ 7, ("Wieleci", Color.FromArgb(255, 246, 218, 74)) },
			{ 8, ("Wieleci", Color.FromArgb(255, 246, 218, 74)) },
			{ 9, ("Wieleci", Color.FromArgb(255, 246, 218, 74)) },
			{ 10, ("Wiślanie", Color.FromArgb(255, 190, 194, 204)) },
			{ 11, ("Mazowszanie", Color.FromArgb(255, 96, 152, 255)) },
			{ 12, ("Mazowszanie", Color.FromArgb(255, 96, 152, 255)) },
			{ 13, ("Mazowszanie", Color.FromArgb(255, 96, 152, 255)) },
			{ 14, ("Pomorzanie", Color.FromArgb(255, 86, 206, 102)) },
			{ 15, ("Pomorzanie", Color.FromArgb(255, 86, 206, 102)) },
			{ 16, ("Pomorzanie", Color.FromArgb(255, 86, 206, 102)) },
			{ 17, ("Wieleci", Color.FromArgb(255, 246, 218, 74)) },
			{ 18, ("Wieleci", Color.FromArgb(255, 246, 218, 74)) },
			{ 19, ("Wieleci", Color.FromArgb(255, 246, 218, 74)) },
			{ 20, ("Pomorzanie", Color.FromArgb(255, 86, 206, 102)) },
			{ 21, ("Pomorzanie", Color.FromArgb(255, 86, 206, 102)) },
			{ 22, ("Wiślanie", Color.FromArgb(255, 190, 194, 204)) },
			{ 23, ("Wiślanie", Color.FromArgb(255, 190, 194, 204)) },
			{ 24, ("Wiślanie", Color.FromArgb(255, 190, 194, 204)) },
			{ 25, ("Wiślanie", Color.FromArgb(255, 190, 194, 204)) },
		};

		readonly ModData modData;
		readonly Action onStart;
		readonly Dictionary<int, MapPreview> powrotMirka = [];
		readonly Dictionary<int, MapPreview> fornalski = [];
		readonly List<MapPreview> slowianie = [];

		readonly ScrollPanelWidget descriptionPanel;
		readonly LabelWidget description;
		readonly SpriteFont descriptionFont;
		readonly LabelWidget missionTitleLabel;
		readonly LabelWidget tribeLabel;
		readonly DropDownButtonWidget difficultyButton;
		readonly DropDownButtonWidget gameSpeedButton;
		readonly ScrollPanelWidget slowianieList;
		readonly ScrollItemWidget slowianieTemplate;

		readonly Dictionary<string, string> missionOptions = [];
		string selectedDifficulty;
		string selectedGameSpeed;

		CampaignTab currentTab = CampaignTab.PowrotMirka;
		int selectedProvince = 1;
		MapPreview selectedMap;

		[ObjectCreator.UseCtor]
		public PolanieMissionBrowserLogic(Widget widget, ModData modData, Action onStart, Action onExit, string initialMap)
		{
			this.modData = modData;
			this.onStart = onStart;
			Game.BeforeGameStart += OnGameStart;

			// Index campaign maps by folder name
			foreach (var p in modData.MapCache.Where(m => m.Class == MapClassification.System && m.Status == MapStatus.Available))
			{
				var folder = Path.GetFileName(p.Path);
				if (folder.StartsWith("powrot-mirka-", StringComparison.Ordinal) &&
					int.TryParse(folder["powrot-mirka-".Length..], out var pmNum))
					powrotMirka[pmNum] = p;
				else if (folder.StartsWith("fornalski-", StringComparison.Ordinal) &&
					int.TryParse(folder["fornalski-".Length..], out var fnNum))
					fornalski[fnNum] = p;
				else if (folder.StartsWith("slowianie-", StringComparison.Ordinal))
					slowianie.Add(p);
			}

			slowianie.Sort((a, b) => string.CompareOrdinal(Path.GetFileName(a.Path), Path.GetFileName(b.Path)));

			// Campaign tabs
			var tabPowrot = widget.Get<ButtonWidget>("TAB_POWROT_MIRKA");
			tabPowrot.IsHighlighted = () => currentTab == CampaignTab.PowrotMirka;
			tabPowrot.OnClick = () => SwitchTab(CampaignTab.PowrotMirka);

			var tabFornalski = widget.Get<ButtonWidget>("TAB_FORNALSKI");
			tabFornalski.IsHighlighted = () => currentTab == CampaignTab.Fornalski;
			tabFornalski.OnClick = () => SwitchTab(CampaignTab.Fornalski);

			var tabSlowianie = widget.Get<ButtonWidget>("TAB_SLOWIANIE");
			tabSlowianie.IsHighlighted = () => currentTab == CampaignTab.Slowianie;
			tabSlowianie.OnClick = () => SwitchTab(CampaignTab.Slowianie);

			// Map vs List containers
			widget.Get("CAMPAIGN_MAP_CONTAINER").IsVisible = () => currentTab != CampaignTab.Slowianie;
			widget.Get("SLAVIC_LIST_CONTAINER").IsVisible = () => currentTab == CampaignTab.Slowianie;

			var mapWidget = widget.Get<PolanieCampaignMapWidget>("CAMPAIGN_MAP");
			mapWidget.GetSelectedProvince = () => selectedProvince;
			mapWidget.OnSelectProvince = SelectProvince;
			mapWidget.OnDoubleClickProvince = prov =>
			{
				SelectProvince(prov);
				if (selectedMap != null)
					StartMissionClicked(onExit);
			};
			mapWidget.GetProvinceTooltip = prov =>
			{
				var dict = currentTab == CampaignTab.Fornalski ? fornalski : powrotMirka;
				if (!dict.TryGetValue(prov, out var p))
					return null;
				var tribe = ProvinceTribes.TryGetValue(prov, out var info) ? info.Name : "";
				return string.IsNullOrEmpty(tribe) ? p.Title : $"{p.Title} ({tribe})";
			};

			// Slavic campaign fallback list
			slowianieList = widget.Get<ScrollPanelWidget>("SLOWIANIE_LIST");
			slowianieTemplate = widget.Get<ScrollItemWidget>("SLOWIANIE_TEMPLATE");
			slowianieList.RemoveChildren();
			foreach (var preview in slowianie)
			{
				var item = ScrollItemWidget.Setup(slowianieTemplate,
					() => selectedMap != null && selectedMap.Uid == preview.Uid,
					() => SelectMap(preview),
					() => StartMissionClicked(onExit));
				item.Get<LabelWithTooltipWidget>("TITLE").GetText = () => preview.Title;
				slowianieList.AddChild(item);
			}

			// Right info panel
			var previewWidget = widget.Get<MapPreviewWidget>("MISSION_PREVIEW");
			previewWidget.Preview = () => selectedMap;

			missionTitleLabel = widget.Get<LabelWidget>("MISSION_SELECTED_TITLE");
			missionTitleLabel.GetText = () => selectedMap?.Title ?? "";

			tribeLabel = widget.Get<LabelWidget>("MISSION_TRIBE_LABEL");
			tribeLabel.GetText = () =>
			{
				if (currentTab == CampaignTab.Slowianie)
					return "Kampania: Zjednoczenie Plemion Słowian";
				var camp = currentTab == CampaignTab.Fornalski ? "K. Fornalski" : "Powrót Mirka";
				return ProvinceTribes.TryGetValue(selectedProvince, out var info)
					? $"{camp} — Plemię: {info.Name}"
					: camp;
			};
			tribeLabel.GetColor = () =>
			{
				if (currentTab != CampaignTab.Slowianie && ProvinceTribes.TryGetValue(selectedProvince, out var info))
					return info.Color;
				return Color.FromArgb(255, 240, 212, 140);
			};

			descriptionPanel = widget.Get<ScrollPanelWidget>("MISSION_DESCRIPTION_PANEL");
			description = descriptionPanel.Get<LabelWidget>("MISSION_DESCRIPTION");
			descriptionFont = Game.Renderer.Fonts[description.Font];

			difficultyButton = widget.Get<DropDownButtonWidget>("DIFFICULTY");
			gameSpeedButton = widget.Get<DropDownButtonWidget>("GAMESPEED");

			var startButton = widget.Get<ButtonWidget>("STARTGAME_BUTTON");
			startButton.OnClick = () => StartMissionClicked(onExit);
			startButton.IsDisabled = () => selectedMap == null;

			widget.Get<ButtonWidget>("BACK_BUTTON").OnClick = () =>
			{
				Ui.CloseWindow();
				onExit();
			};

			// Restore initialMap if provided
			var restored = false;
			if (!string.IsNullOrEmpty(initialMap))
			{
				var uid = modData.MapCache.GetUpdatedMap(initialMap);
				var map = uid == null ? null : modData.MapCache[uid];
				if (map != null)
				{
					var folder = Path.GetFileName(map.Path);
					if (folder.StartsWith("fornalski-", StringComparison.Ordinal) &&
						int.TryParse(folder["fornalski-".Length..], out var fn))
					{
						currentTab = CampaignTab.Fornalski;
						selectedProvince = fn;
						SelectMap(map);
						restored = true;
					}
					else if (folder.StartsWith("powrot-mirka-", StringComparison.Ordinal) &&
						int.TryParse(folder["powrot-mirka-".Length..], out var pm))
					{
						currentTab = CampaignTab.PowrotMirka;
						selectedProvince = pm;
						SelectMap(map);
						restored = true;
					}
					else if (folder.StartsWith("slowianie-", StringComparison.Ordinal))
					{
						currentTab = CampaignTab.Slowianie;
						SelectMap(map);
						restored = true;
					}
				}
			}

			if (!restored)
				SelectProvince(1);

			// Preload minimap previews on background thread
			var allMaps = powrotMirka.Values.Concat(fornalski.Values).Concat(slowianie).ToList();
			new Thread(() =>
			{
				foreach (var m in allMaps)
					m.GetMinimap();
			}).Start();
		}

		void SwitchTab(CampaignTab tab)
		{
			currentTab = tab;
			if (tab == CampaignTab.Slowianie)
			{
				if (slowianie.Count > 0)
					SelectMap(slowianie[0]);
			}
			else
			{
				var dict = tab == CampaignTab.Fornalski ? fornalski : powrotMirka;
				if (!dict.ContainsKey(selectedProvince))
					selectedProvince = 1;
				SelectProvince(selectedProvince);
			}
		}

		void SelectProvince(int prov)
		{
			var dict = currentTab == CampaignTab.Fornalski ? fornalski : powrotMirka;
			if (!dict.TryGetValue(prov, out var preview))
				return;

			selectedProvince = prov;
			SelectMap(preview);
		}

		void SelectMap(MapPreview preview)
		{
			selectedMap = preview;
			descriptionPanel.ScrollToTop();

			new Thread(() =>
			{
				var missionData = preview.WorldActorInfo?.TraitInfoOrDefault<MissionDataInfo>();
				var briefing = "";
				if (missionData != null && !string.IsNullOrEmpty(missionData.Briefing))
					briefing = preview.TryGetMessage(missionData.Briefing, out var tr) ? tr : missionData.Briefing;
				var wrapped = WidgetUtils.WrapText(briefing, description.Bounds.Width, descriptionFont);
				var height = descriptionFont.Measure(wrapped).Y;
				Game.RunAfterTick(() =>
				{
					if (preview == selectedMap)
					{
						description.GetText = () => wrapped;
						description.Bounds.Height = Math.Max(20, height);
						descriptionPanel.Layout.AdjustChildren();
					}
				});
			}).Start();

			RebuildOptions();
		}

		void RebuildOptions()
		{
			if (selectedMap?.WorldActorInfo == null)
				return;

			missionOptions.Clear();
			var allOptions = selectedMap.PlayerActorInfo.TraitInfos<ILobbyOptions>()
				.Concat(selectedMap.WorldActorInfo.TraitInfos<ILobbyOptions>())
				.SelectMany(t => t.LobbyOptions(selectedMap))
				.Where(o => o.IsVisible)
				.ToArray();

			var diff = allOptions.FirstOrDefault(o => o.Id == "difficulty");
			if (diff != null)
			{
				selectedDifficulty ??= diff.DefaultValue;
				missionOptions[diff.Id] = diff.Values.ContainsKey(selectedDifficulty) ? selectedDifficulty : diff.DefaultValue;
				SetupDropdown(difficultyButton, diff, v => selectedDifficulty = v);
			}
			else
			{
				difficultyButton.IsDisabled = () => true;
				difficultyButton.GetText = () => "—";
			}

			var spd = allOptions.FirstOrDefault(o => o.Id == "gamespeed");
			if (spd != null)
			{
				selectedGameSpeed ??= spd.DefaultValue;
				missionOptions[spd.Id] = spd.Values.ContainsKey(selectedGameSpeed) ? selectedGameSpeed : spd.DefaultValue;
				SetupDropdown(gameSpeedButton, spd, v => selectedGameSpeed = v);
			}
			else
			{
				gameSpeedButton.IsDisabled = () => true;
				gameSpeedButton.GetText = () => "—";
			}
		}

		void SetupDropdown(DropDownButtonWidget dropdown, LobbyOption option, Action<string> onChanged)
		{
			dropdown.GetText = () => option.Values.TryGetValue(missionOptions[option.Id], out var v) ? v : "";
			dropdown.IsDisabled = () => option.IsLocked;
			dropdown.OnMouseDown = _ =>
			{
				ScrollItemWidget SetupItem(KeyValuePair<string, string> c, ScrollItemWidget tmpl)
				{
					var item = ScrollItemWidget.Setup(tmpl,
						() => missionOptions[option.Id] == c.Key,
						() =>
						{
							missionOptions[option.Id] = c.Key;
							onChanged(c.Key);
						});
					item.Get<LabelWidget>("LABEL").GetText = () => c.Value;
					return item;
				}

				dropdown.ShowDropDown("LABEL_DROPDOWN_TEMPLATE", option.Values.Count * 30, option.Values, SetupItem);
			};
		}

		void StartMissionClicked(Action onExit)
		{
			if (selectedMap == null)
				return;

			var map = modData.MapCache.GetUpdatedMap(selectedMap.Uid);
			if (map == null)
			{
				Game.Disconnect();
				Ui.CloseWindow();
				onExit();
				return;
			}

			selectedMap = modData.MapCache[map];
			var orders = new List<Order>();
			foreach (var opt in missionOptions)
				orders.Add(Order.Command($"option {opt.Key} {opt.Value}"));
			orders.Add(Order.Command($"state {Session.ClientState.Ready}"));

			Game.CreateAndStartLocalServer(selectedMap.Uid, orders);
		}

		void OnGameStart()
		{
			Ui.CloseWindow();
			DiscordService.UpdateStatus(DiscordState.PlayingCampaign);
			onStart();
		}

		bool disposed;
		protected override void Dispose(bool disposing)
		{
			if (disposing && !disposed)
			{
				disposed = true;
				Game.BeforeGameStart -= OnGameStart;
			}

			base.Dispose(disposing);
		}
	}
}
