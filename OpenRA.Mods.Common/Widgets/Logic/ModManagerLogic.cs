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
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using OpenRA.Support;
using OpenRA.Widgets;

namespace OpenRA.Mods.Common.Widgets.Logic
{
	public class ModManagerLogic : ChromeLogic
	{
		const string ModRepositoryUrl = "https://raw.githubusercontent.com/nurbsn/OpenRA.Android/main/mod-repository.json";

		[FluentReference]
		const string ModActive = "button-mod-active";

		[FluentReference]
		const string ModSwitch = "button-mod-switch";

		[FluentReference]
		const string ModDelete = "button-delete-mod";

		[FluentReference]
		const string ModActiveTag = "label-mod-active-tag";

		[FluentReference]
		const string ModVersion = "label-mod-version";

		[FluentReference]
		const string StorageErrorEmpty = "label-storage-error-empty";

		[FluentReference]
		const string StorageSaved = "label-storage-saved";

		[FluentReference]
		const string DownloadErrorUrl = "label-download-error-url";

		[FluentReference]
		const string DownloadErrorProtocol = "label-download-error-protocol";

		[FluentReference]
		const string DownloadConnecting = "label-download-connecting";

		[FluentReference]
		const string DownloadInstalling = "label-download-installing";

		[FluentReference]
		const string DownloadSuccess = "label-download-success";

		[FluentReference]
		const string RepoLoading = "label-repo-loading";

		[FluentReference]
		const string RepoLoaded = "label-repo-loaded";

		[FluentReference]
		const string RepoFallback = "label-repo-fallback";

		[FluentReference]
		const string RepoInstall = "button-repo-install";

		[FluentReference]
		const string RepoInstalled = "button-repo-installed";

		static readonly JsonSerializerOptions RepoJsonOptions = new()
		{
			PropertyNameCaseInsensitive = true
		};

		sealed class ModRepoManifest
		{
			[JsonPropertyName("mods")]
			public List<ModRepoEntry> Mods { get; set; }
		}

		sealed class ModRepoEntry
		{
			[JsonPropertyName("id")]
			public string Id { get; set; }

			[JsonPropertyName("name")]
			public string Name { get; set; }

			[JsonPropertyName("version")]
			public string Version { get; set; }

			[JsonPropertyName("description")]
			public string Description { get; set; }

			[JsonPropertyName("url")]
			public string Url { get; set; }
		}

		readonly ModData modData;

		// Tab controls
		readonly ButtonWidget tabMods;
		readonly ButtonWidget tabDownload;
		readonly ButtonWidget tabStorage;

		readonly Widget panelMods;
		readonly Widget panelDownload;
		readonly Widget panelStorage;

		// Mod list tab
		readonly ScrollPanelWidget modList;
		readonly ScrollItemWidget modTemplate;
		string selectedMod;

		// Download tab
		readonly TextFieldWidget urlInput;
		readonly ButtonWidget downloadButton;
		readonly ScrollPanelWidget repoList;
		readonly ScrollItemWidget repoItemTemplate;
		readonly ButtonWidget repoRefreshButton;
		List<ModRepoEntry> repoMods = CreateFallbackRepoMods();
		string selectedRepoUrl;
		string repoStatus = "";
		bool isLoadingRepo;
		bool repoLoadedOnce;
		int downloadPercentage;
		string downloadStatus = FluentProvider.GetMessage("label-ready-download");
		bool isDownloading;

		string activeTab = "mods";

		// Storage tab
		readonly TextFieldWidget pathInput;
		string storageStatus = "";

		[ObjectCreator.UseCtor]
		public ModManagerLogic(Widget widget, ModData modData, Action onExit)
		{
			this.modData = modData;

			// Tabs
			tabMods = widget.Get<ButtonWidget>("TAB_MODS");
			tabDownload = widget.Get<ButtonWidget>("TAB_DOWNLOAD");
			tabStorage = widget.Get<ButtonWidget>("TAB_STORAGE");

			panelMods = widget.Get("PANEL_MODS");
			panelDownload = widget.Get("PANEL_DOWNLOAD");
			panelStorage = widget.Get("PANEL_STORAGE");

			panelMods.IsVisible = () => activeTab == "mods";
			panelDownload.IsVisible = () => activeTab == "download";
			panelStorage.IsVisible = () => activeTab == "storage";

			tabMods.IsHighlighted = () => activeTab == "mods";
			tabDownload.IsHighlighted = () => activeTab == "download";
			tabStorage.IsHighlighted = () => activeTab == "storage";

			tabMods.OnClick = () => activeTab = "mods";
			tabDownload.OnClick = () =>
			{
				activeTab = "download";
				if (!repoLoadedOnce && !isLoadingRepo)
					FetchModRepository();
			};
			tabStorage.OnClick = () => activeTab = "storage";

			// Mod list
			modList = widget.Get<ScrollPanelWidget>("MOD_LIST");
			modTemplate = widget.Get<ScrollItemWidget>("MOD_TEMPLATE");
			selectedMod = modData.Manifest.Id;

			var refreshButton = widget.Get<ButtonWidget>("REFRESH_BUTTON");
			refreshButton.OnClick = () =>
			{
				Game.RefreshInstalledMods();
				BuildModList();
			};

			// Download
			urlInput = widget.Get<TextFieldWidget>("URL_INPUT");
			downloadButton = widget.Get<ButtonWidget>("DOWNLOAD_BUTTON");
			downloadButton.OnClick = () => StartDownload(urlInput.Text);
			downloadButton.IsDisabled = () => isDownloading;

			var pasteButton = widget.Get<ButtonWidget>("PASTE_BUTTON");
			pasteButton.OnClick = () =>
			{
				try
				{
					var text = Game.Renderer.GetClipboardText();
					if (!string.IsNullOrWhiteSpace(text))
						urlInput.Text = text.Trim();
				}
				catch { }
			};

			var progressBar = widget.Get<ProgressBarWidget>("PROGRESS_BAR");
			progressBar.GetPercentage = () => downloadPercentage;

			var statusLabel = widget.Get<LabelWidget>("STATUS_LABEL");
			statusLabel.GetText = () => downloadStatus;

			// Remote mod repository
			repoList = widget.GetOrNull<ScrollPanelWidget>("REPO_LIST");
			repoItemTemplate = repoList?.GetOrNull<ScrollItemWidget>("REPO_ITEM_TEMPLATE");
			repoRefreshButton = widget.GetOrNull<ButtonWidget>("REPO_REFRESH_BUTTON");
			if (repoRefreshButton != null)
			{
				repoRefreshButton.IsDisabled = () => isLoadingRepo;
				repoRefreshButton.OnClick = FetchModRepository;
			}

			var repoStatusLabel = widget.GetOrNull<LabelWidget>("REPO_STATUS_LABEL");
			if (repoStatusLabel != null)
				repoStatusLabel.GetText = () => repoStatus;

			BuildRepoList();

			// Storage
			pathInput = widget.Get<TextFieldWidget>("PATH_INPUT");
			pathInput.Text = Game.GetCustomContentPath() ?? "";

			var presetShared = widget.GetOrNull<ButtonWidget>("PRESET_SHARED");
			var presetDownload = widget.GetOrNull<ButtonWidget>("PRESET_DOWNLOAD");
			var presetDocuments = widget.GetOrNull<ButtonWidget>("PRESET_DOCUMENTS");
			if (OperatingSystem.IsAndroid())
			{
				if (presetShared != null)
					presetShared.OnClick = () => pathInput.Text = "/storage/emulated/0/OpenRA";

				if (presetDownload != null)
					presetDownload.OnClick = () => pathInput.Text = "/storage/emulated/0/Download/OpenRA";

				if (presetDocuments != null)
					presetDocuments.OnClick = () => pathInput.Text = "/storage/emulated/0/Documents/OpenRA";
			}
			else
			{
				var userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
				var docsDir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
				var sharedPath = Path.Combine(userHome, "OpenRA");
				var downloadPath = Path.Combine(userHome, "Downloads", "OpenRA");
				var docsPath = Path.Combine(string.IsNullOrEmpty(docsDir) ? userHome : docsDir, "OpenRA", "Content");

				if (presetShared != null)
				{
					presetShared.GetText = () => sharedPath;
					presetShared.OnClick = () => pathInput.Text = sharedPath;
				}

				if (presetDownload != null)
				{
					presetDownload.GetText = () => downloadPath;
					presetDownload.OnClick = () => pathInput.Text = downloadPath;
				}

				if (presetDocuments != null)
				{
					presetDocuments.GetText = () => docsPath;
					presetDocuments.OnClick = () => pathInput.Text = docsPath;
				}
			}

			var presetDefault = widget.GetOrNull<ButtonWidget>("PRESET_DEFAULT");
			if (presetDefault != null)
				presetDefault.OnClick = () => pathInput.Text = Path.Combine(Platform.SupportDir, "Content");

			var applyStorageButton = widget.Get<ButtonWidget>("APPLY_STORAGE_BUTTON");
			applyStorageButton.OnClick = ApplyStoragePath;

			var storageStatusLabel = widget.Get<LabelWidget>("STORAGE_STATUS_LABEL");
			storageStatusLabel.GetText = () => storageStatus;

			// Close button
			var closeButton = widget.Get<ButtonWidget>("CLOSE_BUTTON");
			closeButton.OnClick = () =>
			{
				Ui.CloseWindow();
				onExit?.Invoke();
			};

			BuildModList();
		}

		static string GetModDisplayName(string modId, Manifest manifest)
		{
			switch (modId.ToLowerInvariant())
			{
				case "ra": return "Command & Conquer: Red Alert";
				case "cnc": return "Command & Conquer: Tiberian Dawn";
				case "d2k": return "Dune 2000";
				case "ts": return "Command & Conquer: Tiberian Sun";
				case "polanie": return "Polanie (1996 / Słowianie RTS)";
				case "sa": return "OpenSA (Swarm Assault)";
				case "hv": return "OpenHV (Hard Vacuum)";
				case "tdhd": return "Command & Conquer: Tiberian Dawn HD";
				case "ss": return "Command & Conquer: Sole Survivor";
				case "dr": return "OpenDR (Dark Reign)";
				case "raclassic": return "Red Alert Classic";
				case "sungrid": return "Sungrid Protocol";
				case "ca": return "Combined Arms";
				case "rv": return "Romanov's Vengeance";
				case "sp": return "Shattered Paradise";
				default:
					var title = manifest.Metadata.Title;
					if (string.IsNullOrEmpty(title) || title == "mod-title")
						return modId.ToUpperInvariant();

					if (FluentProvider.TryGetMessage(title, out var translated))
						return translated;

					return title;
			}
		}

		void BuildModList()
		{
			modList.RemoveChildren();
			if (Game.Mods == null)
				return;

			var currentModId = modData.Manifest.Id;

			foreach (var kv in Game.Mods)
			{
				var modId = kv.Key;
				var manifest = kv.Value;

				var item = ScrollItemWidget.Setup(
					modTemplate,
					() => selectedMod == modId,
					() => selectedMod = modId,
					() =>
					{
						if (modId != currentModId)
							Game.SwitchMod(modId);
					});

				// Skip hidden helper packages, internal content installer packages, composite all, and unbundled/disabled mods (ts)
				if (manifest.Metadata.Hidden
					|| modId.EndsWith("-content", StringComparison.OrdinalIgnoreCase)
					|| modId.Equals("all", StringComparison.OrdinalIgnoreCase)
					|| modId.Equals("ts", StringComparison.OrdinalIgnoreCase))
					continue;

				var isActive = modId == currentModId;
				var title = GetModDisplayName(modId, manifest);

				var version = manifest.Metadata.Version;
				if (string.IsNullOrEmpty(version) || version == "{DEV_VERSION}")
					version = Game.EngineVersion;

				var versionLabelTranslated = FluentProvider.GetMessage(ModVersion);
				var versionStr = $"{modId} ({versionLabelTranslated}: {version})";

				var titleLabel = item.Get<LabelWidget>("TITLE");
				titleLabel.GetText = () => title;

				var versionLabel = item.Get<LabelWidget>("ID_VERSION");
				versionLabel.GetText = () => versionStr;

				var statusLabel = item.Get<LabelWidget>("STATUS");
				statusLabel.GetText = () => isActive ? FluentProvider.GetMessage(ModActiveTag) : "";
				statusLabel.IsVisible = () => isActive;

				var switchButton = item.Get<ButtonWidget>("SWITCH_BUTTON");
				switchButton.GetText = () => isActive ? FluentProvider.GetMessage(ModActive) : FluentProvider.GetMessage(ModSwitch);
				switchButton.IsDisabled = () => isActive;
				if (!isActive)
				{
					var targetMod = modId;
					switchButton.OnClick = () => Game.SwitchMod(targetMod);
				}

				var deleteButton = item.GetOrNull<ButtonWidget>("DELETE_BUTTON");
				if (deleteButton != null)
				{
					var customModsRoot = Game.GetCustomModsPath();
					var modPath = manifest.Package?.Name;
					var isInCustomMods = !string.IsNullOrEmpty(customModsRoot) &&
						!string.IsNullOrEmpty(modPath) &&
						Path.GetFullPath(modPath).StartsWith(Path.GetFullPath(customModsRoot), StringComparison.OrdinalIgnoreCase) &&
						Directory.Exists(modPath);
					var canDelete = !isActive && !modId.Equals("ra", StringComparison.OrdinalIgnoreCase) && isInCustomMods;

					deleteButton.IsVisible = () => !isActive && !modId.Equals("ra", StringComparison.OrdinalIgnoreCase);
					deleteButton.IsDisabled = () => !canDelete;
					deleteButton.GetText = () => FluentProvider.GetMessage(ModDelete);
					if (canDelete)
					{
						var deletePath = modPath;
						deleteButton.OnClick = () =>
						{
							try
							{
								if (Directory.Exists(deletePath))
									Directory.Delete(deletePath, true);
								Game.RefreshInstalledMods();
								BuildModList();
								BuildRepoList();
							}
							catch (Exception ex)
							{
								downloadStatus = $"Error: {ex.Message}";
							}
						};
					}
				}

				modList.AddChild(item);
			}
		}

		void ApplyStoragePath()
		{
			try
			{
				var path = pathInput.Text.Trim();
				if (string.IsNullOrWhiteSpace(path))
				{
					storageStatus = FluentProvider.GetMessage(StorageErrorEmpty);
					return;
				}

				Game.Settings.Game.CustomContentPath = path;
				Game.EnsureCustomContentPaths();
				Game.Settings.Game.Save();
				Game.RefreshInstalledMods();
				BuildModList();

				storageStatus = FluentProvider.GetMessage(StorageSaved);
			}
			catch (Exception ex)
			{
				storageStatus = $"Error: {ex.Message}";
			}
		}

		void StartDownload(string url)
		{
			if (isDownloading)
				return;

			if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
			{
				downloadStatus = FluentProvider.GetMessage(DownloadErrorUrl);
				return;
			}

			if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
			{
				downloadStatus = FluentProvider.GetMessage(DownloadErrorProtocol);
				return;
			}

			isDownloading = true;
			downloadPercentage = 0;
			downloadStatus = FluentProvider.GetMessage(DownloadConnecting);

			Task.Run(async () =>
			{
				try
				{
					using (var client = HttpClientFactory.Create())
					{
						using (var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead))
						{
							if (!response.IsSuccessStatusCode)
							{
								downloadStatus = $"HTTP {(int)response.StatusCode}";
								isDownloading = false;
								return;
							}

							var filename = response.Content.Headers.ContentDisposition?.FileName?.Trim('\"');
							if (string.IsNullOrEmpty(filename))
								filename = Path.GetFileName(uri.LocalPath);

							if (string.IsNullOrEmpty(filename))
								filename = "mod_" + DateTime.Now.Ticks + ".zip";

							var customMods = Game.GetCustomModsPath();
							if (string.IsNullOrEmpty(customMods))
								customMods = Path.Combine(Platform.SupportDir, "Content", "mods");

							Directory.CreateDirectory(customMods);

							var tempArchive = Path.Combine(customMods, filename + ".downloading");
							downloadStatus = $"{filename}...";

							await using (var fs = new FileStream(tempArchive, FileMode.Create, FileAccess.Write, FileShare.None))
							{
								await response.ReadAsStreamWithProgress(fs, (total, received, percentage) =>
								{
									downloadPercentage = percentage;
									if (total > 0)
										downloadStatus = $"{percentage}% ({received / 1024} KB / {total / 1024} KB)";
									else
										downloadStatus = $"{received / 1024} KB";
								}, CancellationToken.None);
							}

							downloadStatus = FluentProvider.GetMessage(DownloadInstalling);
							downloadPercentage = 100;

							var isZipOrOramod = filename.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ||
												filename.EndsWith(".oramod", StringComparison.OrdinalIgnoreCase);

							var targetSubdir = Path.GetFileNameWithoutExtension(filename);
							var modDestination = Path.Combine(customMods, targetSubdir);

							if (isZipOrOramod)
							{
								try
								{
									await using (var archive = await ZipFile.OpenReadAsync(tempArchive))
									{
										var hasDirectModYaml = archive.Entries.Any(e => e.FullName.Equals("mod.yaml", StringComparison.OrdinalIgnoreCase));
										var extractPath = hasDirectModYaml ? modDestination : customMods;

										Directory.CreateDirectory(extractPath);
										await archive.ExtractToDirectoryAsync(extractPath, overwriteFiles: true);
									}

									File.Delete(tempArchive);
								}
								catch
								{
									// Fallback: keep archive file directly
									var finalFile = Path.Combine(customMods, filename);
									if (File.Exists(finalFile))
										File.Delete(finalFile);
									File.Move(tempArchive, finalFile);
								}
							}
							else
							{
								var finalFile = Path.Combine(customMods, filename);
								if (File.Exists(finalFile))
									File.Delete(finalFile);
								File.Move(tempArchive, finalFile);
							}

							downloadStatus = FluentProvider.GetMessage(DownloadSuccess);
							isDownloading = false;

							Game.RunAfterTick(() =>
							{
								Game.RefreshInstalledMods();
								BuildModList();
								BuildRepoList();
							});
						}
					}
				}
				catch (Exception ex)
				{
					downloadStatus = $"Error: {ex.Message}";
					isDownloading = false;
				}
			});
		}

		static List<ModRepoEntry> CreateFallbackRepoMods() =>
		[
			new()
			{
				Id = "cnc",
				Name = "Command & Conquer: Tiberian Dawn",
				Version = "bleed-20261017",
				Description = "Classic Tiberian Dawn RTS with mobile touch controls",
				Url = "https://github.com/nurbsn/OpenRA.Android/releases/download/v1.0.12/cnc.oramod"
			},
			new()
			{
				Id = "d2k",
				Name = "Dune 2000",
				Version = "bleed-20261017",
				Description = "Dune 2000 battle for Arrakis with vertical mobile controls",
				Url = "https://github.com/nurbsn/OpenRA.Android/releases/download/v1.0.12/d2k.oramod"
			},
			new()
			{
				Id = "polanie",
				Name = "Polanie (1996 / Słowianie RTS)",
				Version = "20261227",
				Description = "Classic Polish Slavic RTS with interactive campaign map & 3 campaigns recreated on OpenRA",
				Url = "https://github.com/nurbsn/OpenRA.Android/releases/download/v1.0.13/polanie.oramod"
			},
			new()
			{
				Id = "sa",
				Name = "OpenSA (Swarm Assault)",
				Version = "20261026",
				Description = "Fast-paced insect RTS remake with mobile Mod Manager & controls",
				Url = "https://github.com/nurbsn/OpenRA.Android/releases/download/v1.0.12/sa.oramod"
			},
			new()
			{
				Id = "hv",
				Name = "OpenHV (Hard Vacuum)",
				Version = "20261026",
				Description = "Open-source sci-fi pixel-art RTS (100% free & offline assets)",
				Url = "https://github.com/nurbsn/OpenRA.Android/releases/download/v1.0.12/hv.oramod"
			},
			new()
			{
				Id = "tdhd",
				Name = "Command & Conquer: Tiberian Dawn HD",
				Version = "20261026",
				Description = "Tiberian Dawn using C&C Remastered HD assets (requires Remastered content)",
				Url = "https://github.com/nurbsn/OpenRA.Android/releases/download/v1.0.12/tdhd.oramod"
			},
			new()
			{
				Id = "ss",
				Name = "Command & Conquer: Sole Survivor",
				Version = "20261026",
				Description = "Classic hero-unit arena RTS mod adapted for nOpenRA",
				Url = "https://github.com/nurbsn/OpenRA.Android/releases/download/v1.0.12/ss.oramod"
			},
			new()
			{
				Id = "dr",
				Name = "OpenDR (Dark Reign)",
				Version = "20261026",
				Description = "Dark Reign RTS recreation adapted for nOpenRA",
				Url = "https://github.com/nurbsn/OpenRA.Android/releases/download/v1.0.12/dr.oramod"
			},
			new()
			{
				Id = "raclassic",
				Name = "Red Alert Classic",
				Version = "20261026",
				Description = "Faithful classic Red Alert ruleset using bundled RA assets",
				Url = "https://github.com/nurbsn/OpenRA.Android/releases/download/v1.0.12/raclassic.oramod"
			},
			new()
			{
				Id = "sungrid",
				Name = "Sungrid Protocol",
				Version = "20261026",
				Description = "Solarpunk Red Alert total conversion using bundled RA assets",
				Url = "https://github.com/nurbsn/OpenRA.Android/releases/download/v1.0.12/sungrid.oramod"
			},
			new()
			{
				Id = "ca",
				Name = "Combined Arms",
				Version = "latest",
				Description = "Red Alert + Tiberian Dawn + Tiberian Sun crossover RTS mod",
				Url = "https://github.com/MustaSpike/OpenRA-Combined-Arms/releases/latest/download/Combined-Arms.zip"
			},
			new()
			{
				Id = "rv",
				Name = "Romanov's Vengeance",
				Version = "latest",
				Description = "Red Alert 2 / Yuri's Revenge recreation on the OpenRA engine",
				Url = "https://github.com/RA2-In-OpenRA/Romanovs-Vengeance/releases/latest/download/rv.oramod"
			},
			new()
			{
				Id = "sp",
				Name = "Shattered Paradise",
				Version = "latest",
				Description = "Expanded Tiberian Sun mod with 5 playable factions",
				Url = "https://github.com/Shattered-Paradise/Shattered-Paradise/releases/latest/download/sp.oramod"
			}
		];

		void FetchModRepository()
		{
			if (isLoadingRepo)
				return;

			isLoadingRepo = true;
			repoStatus = FluentProvider.GetMessage(RepoLoading);

			Task.Run(async () =>
			{
				try
				{
					using (var client = HttpClientFactory.Create())
					{
						client.Timeout = TimeSpan.FromSeconds(15);
						var json = await client.GetStringAsync(ModRepositoryUrl);
						var manifest = JsonSerializer.Deserialize<ModRepoManifest>(json, RepoJsonOptions);
						var entries = manifest?.Mods?.Where(m => !string.IsNullOrWhiteSpace(m?.Url) && !string.IsNullOrWhiteSpace(m.Name)).ToList();

						Game.RunAfterTick(() =>
						{
							if (entries != null && entries.Count > 0)
							{
								repoMods = entries;
								repoLoadedOnce = true;
								repoStatus = $"{FluentProvider.GetMessage(RepoLoaded)} ({entries.Count})";
							}
							else
								repoStatus = FluentProvider.GetMessage(RepoFallback);

							isLoadingRepo = false;
							BuildRepoList();
						});
					}
				}
				catch
				{
					Game.RunAfterTick(() =>
					{
						repoStatus = FluentProvider.GetMessage(RepoFallback);
						isLoadingRepo = false;
						BuildRepoList();
					});
				}
			});
		}

		void BuildRepoList()
		{
			if (repoList == null || repoItemTemplate == null)
				return;

			repoList.RemoveChildren();

			foreach (var mod in repoMods)
			{
				var entry = mod;
				var item = ScrollItemWidget.Setup(
					repoItemTemplate,
					() => selectedRepoUrl == entry.Url,
					() =>
					{
						selectedRepoUrl = entry.Url;
						urlInput.Text = entry.Url;
					},
					() =>
					{
						urlInput.Text = entry.Url;
						StartDownload(entry.Url);
					});

				var isInstalled = !string.IsNullOrWhiteSpace(entry.Id) && Game.Mods != null && Game.Mods.ContainsKey(entry.Id);
				var titleText = string.IsNullOrWhiteSpace(entry.Version) ? entry.Name : $"{entry.Name} ({entry.Version})";

				var titleLabel = item.Get<LabelWidget>("REPO_TITLE");
				titleLabel.GetText = () => titleText;

				var descLabel = item.Get<LabelWidget>("REPO_DESC");
				descLabel.GetText = () => entry.Description ?? entry.Url;

				var installButton = item.Get<ButtonWidget>("REPO_INSTALL_BUTTON");
				installButton.GetText = () => isInstalled
					? FluentProvider.GetMessage(RepoInstalled)
					: FluentProvider.GetMessage(RepoInstall);
				installButton.IsDisabled = () => isDownloading;
				installButton.OnClick = () =>
				{
					selectedRepoUrl = entry.Url;
					urlInput.Text = entry.Url;
					StartDownload(entry.Url);
				};

				repoList.AddChild(item);
			}
		}
	}
}
