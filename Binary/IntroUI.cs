using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using Binary.Interact;
using Binary.Properties;
using Binary.Prompt;
using Endscript.Core;
using Endscript.Enums;
using Endscript.Profiles;
using Endscript.Commands;
using Nikki.Core;
using CoreExtensions.Management;



namespace Binary
{
	public partial class IntroUI : Form
	{
		private readonly string _endscript;

		public IntroUI() : this(null) { }

		public IntroUI(string endscript)
		{
			this._endscript = endscript;
			this.InitializeComponent();
			this.IntroPictureUser.Image = Resources.User;
			this.IntroPictureModder.Image = Resources.Modder;
			this.PictureBoxDiscord.Image = Resources.Discord;
			this.PictureBoxUpdates.Image = Resources.Update;

			this.PictureBoxAutoBackups.Image = Configurations.Default.AutoBackups
				? Resources.EnableBackups : Resources.DisableBackups;

			this.PictureBoxMaximized.Image = Configurations.Default.StartMaximized
				? Resources.EnableMaximize : Resources.DisableMaximize;

			this.PictureBoxTheme.Image = Configurations.Default.DarkTheme
				? Resources.EnableTheme : Resources.DisableTheme;

			this.PictureBoxSoon.Image = Configurations.Default.SoonFeature
				? Resources.EnableSoon : Resources.DisableSoon;

			this.IntroToolTip.SetToolTip(this.IntroPictureUser, "Launch Binary for Users");
			this.IntroToolTip.SetToolTip(this.IntroPictureModder, "Launch Binary for Modders");
			this.IntroToolTip.SetToolTip(this.PictureBoxUpdates, "Check updates for Binary");
			this.IntroToolTip.SetToolTip(this.PictureBoxDiscord, "Join official Discord server");
			this.IntroToolTip.SetToolTip(this.PictureBoxTheme, "Turn on Dark Theme");
			this.IntroToolTip.SetToolTip(this.PictureBoxMaximized, "Start editor in maximized mode");
			this.IntroToolTip.SetToolTip(this.PictureBoxAutoBackups, "Enable auto backups");
			this.IntroToolTip.SetToolTip(this.PictureBoxSoon, "Coming Soon TM");

			this.ToggleTheme();
		}

		#region Theme

		private void ToggleTheme()
		{
			this.BackColor = Theme.MainBackColor;
			this.ForeColor = Theme.MainForeColor;
			this.IntroPanelModder.BackColor = Theme.ButtonBackColor;
			this.IntroPanelUser.BackColor = Theme.ButtonBackColor;
			this.LabelBinary.ForeColor = Theme.LabelTextColor;
		}

		#endregion

		private void IntroPictureUser_Click(object sender, EventArgs e)
		{
			#if !DEBUG
			try
			{
			#endif

				this.UserInteract();
				ForcedX.GCCollect();

			#if !DEBUG
			}
			catch (Exception ex)
			{

				MessageBox.Show(ex.GetLowestMessage(), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

			}
			#endif
		}

		private void IntroPictureModder_Click(object sender, EventArgs e)
		{
			// If password check was not done yet (deprecated)
			/*
			if (!Configurations.Default.PassPassed)
			{
				using var form = new ModderPass();
				
				if (form.ShowDialog() != DialogResult.OK)
				{
			
					return;
			
				}
			
			}
			*/

			this.ModderInteract();
			ForcedX.GCCollect();
		}

		internal static string GetGameDirectory(GameINT game)
		{
			var saved = GetSavedDirectory(game);

			if (saved != null) return saved;

			return ChooseGameDirectory(game, null);
		}

		internal static string GetSavedDirectory(GameINT game)
		{
			var saved = ReadSavedDirectories();

			return saved.TryGetValue(game.ToString(), out var path) && Directory.Exists(path) ? path : null;
		}

		// Shows the folder picker (pre-filled with initial when it exists) and saves the choice for the game.
		internal static string ChooseGameDirectory(GameINT game, string initial)
		{
			using var browser = new FolderBrowserDialog()
			{
				Description = $"Select Need for Speed: {game} directory to modify.",
				RootFolder = Environment.SpecialFolder.MyComputer,
				UseDescriptionForTitle = true,
				AutoUpgradeEnabled = false,
			};

			if (initial != null && Directory.Exists(initial)) browser.SelectedPath = initial;

			if (browser.ShowDialog() != DialogResult.OK) return null;

			var saved = ReadSavedDirectories();
			saved[game.ToString()] = browser.SelectedPath;
			Configurations.Default.GameDirectories = String.Join("|", saved.Select(pair => $"{pair.Key}={pair.Value}"));
			Configurations.Default.Save();

			return browser.SelectedPath;
		}

		private static System.Collections.Generic.Dictionary<string, string> ReadSavedDirectories()
		{
			var result = new System.Collections.Generic.Dictionary<string, string>();
			var entries = (Configurations.Default.GameDirectories ?? String.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries);

			foreach (var entry in entries)
			{
				var split = entry.IndexOf('=');
				if (split > 0) result[entry.Substring(0, split)] = entry.Substring(split + 1);
			}

			return result;
		}

		private void UserInteract()
		{
			var launcher = this._endscript;

			if (launcher == null)
			{
				using var dialog = new OpenFileDialog()
				{
					CheckFileExists = true,
					Filter = "Endscript Files|*.end",
					Multiselect = false,
					Title = "Select main Endscript (.end) file to install",
				};

				if (dialog.ShowDialog() != DialogResult.OK) return;

				launcher = dialog.FileName;
			}

			Launch.Deserialize(launcher, out Launch launch);

			if (launch.UsageID != eUsage.User)
			{

				throw new Exception($"Usage type of the endscript is stated to be {launch.Usage}, while should be User. Open it with the Modder option instead.");

			}

			if (launch.GameID == GameINT.None)
			{

				throw new Exception($"Invalid stated game type named {launch.Game}");

			}

			var directory = GetGameDirectory(launch.GameID);
			if (directory == null) return;

			launch.Directory = directory;
			launch.ThisDir = Path.GetDirectoryName(launcher);
			launch.CheckEndscript();
			launch.CheckFiles();
			launch.LoadLinks();

			var endscript = Path.Combine(launch.ThisDir, launch.Endscript);
			var parser = new EndScriptParser(endscript);
			BaseCommand[] commands;

			try
			{

				commands = parser.Read();

			}
			catch (Exception ex)
			{

				var error = $"Error has occured -> File: {parser.CurrentFile}, Line: {parser.CurrentIndex}" +
					Environment.NewLine + $"Command: [{parser.CurrentLine}]" + Environment.NewLine +
					$"Error: {ex.GetLowestMessage()}";

				MessageBox.Show(error, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;

			}

			var profile = BaseProfile.NewProfile(launch.GameID, launch.Directory);
			var exceptions = profile.Load(launch);

			if (exceptions.Length > 0)
			{
				
				foreach (var exception in exceptions)
				{

					MessageBox.Show(exception, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

				}

				MessageBox.Show($"Unable to execute endscript because of the errors.", "Fatal", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;

			}

			this.EnsureBackups(profile);

			var manager = new EndScriptManager(profile, commands, endscript);

			try
			{

				manager.CommandChase();

				while (!manager.ProcessScript())
				{

					var command = manager.CurrentCommand;

					if (command is CheckboxCommand checkbox)
					{

						using var input = new Check(checkbox.Description, true);
						input.ShowDialog();
						checkbox.Choice = input.Value ? 1 : 0;

						#if DEBUG
						Console.WriteLine($"Checkbox pending : option {input.Value} was chosen by user");
						#endif

					}
					else if (command is ComboboxCommand combobox)
					{

						var options = new string[combobox.Options.Length];
						for (int i = 0; i < options.Length; ++i) options[i] = combobox.Options[i].Name;
						using var input = new Combo(options, combobox.Description, true);
						input.ShowDialog();
						combobox.Choice = input.Value < 0 ? 0 : input.Value;

						#if DEBUG
						Console.WriteLine($"Checkbox pending : option {input.Value} was chosen by user");
						#endif

					}

				}

			}
			catch (Exception ex)
			{

				MessageBox.Show(ex.GetLowestMessage(), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
				MessageBox.Show("Execution has been interrupted", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;

			}

			var script = Path.GetFileName(launcher);

			if (manager.Errors.Any())
			{

				Utils.WriteErrorsToLog(manager.Errors, launcher);
				MessageBox.Show($"Script {script} has been applied, however, {manager.Errors.Count()} errors " +
					$"has been detected. Check EndError.log for more information", "Information",
					MessageBoxButtons.OK, MessageBoxIcon.Warning);

			}
			else
			{

				MessageBox.Show($"Script {script} has been successfully applied",
					"Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

			}

			var save = MessageBox.Show("Would you like to save files?", "Prompt", 
				MessageBoxButtons.YesNo, MessageBoxIcon.Question);

			if (save == DialogResult.Yes)
			{

				var errors = profile.Save();

				if (errors.Length > 0)
				{

					foreach (var error in errors)
					{

						MessageBox.Show(error, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

					}

				}
				else
				{

					this.AskForGameRun(profile);
				
				}
			
			}
		}
	
		private void ModderInteract()
		{
			string launcher = this._endscript;
			string directory = null;

			if (launcher != null)
			{

				Launch.Deserialize(launcher, out Launch launch);

				// User launchers have no modder install of their own, so use the saved game install.
				if (launch.UsageID != eUsage.Modder)
				{

					directory = GetGameDirectory(launch.GameID);
					if (directory == null) return;

				}

			}

			this.Hide();
			var start = FormStartPosition.CenterScreen;
			var state = Configurations.Default.StartMaximized
				? FormWindowState.Maximized
				: FormWindowState.Normal;

			using (var editor = new Editor(launcher, directory) { StartPosition = start, WindowState = state })
			{

				editor.ShowDialog();
			
			}

			this.Show();
		}

		private void EnsureBackups(BaseProfile profile)
		{
			foreach (var sdb in profile)
			{

				var orig = sdb.FullPath;
				var back = $"{orig}.bacc";
				if (!File.Exists(back)) File.Copy(orig, back, true);

			}
		}

		private void AskForGameRun(BaseProfile profile)
		{
			var result = MessageBox.Show("Do you wish to run the game?", "Prompt",
				MessageBoxButtons.YesNo, MessageBoxIcon.Question);

			if (result == DialogResult.Yes)
			{

				try
				{

					var path = profile.Directory;
					var game = profile.GameINT;
					var exe = path;

					exe += game switch
					{
						GameINT.Carbon => @"\NFSC.EXE",
						GameINT.MostWanted => @"\SPEED.EXE",
						GameINT.Prostreet => @"\NFS.EXE",
						GameINT.Undercover => @"\NFS.EXE",
						GameINT.Underground1 => @"\SPEED.EXE",
						GameINT.Underground2 => @"\SPEED2.EXE",
						_ => throw new Exception($"Game {game} is an invalid game type")
					};

					Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = path });

				}
				catch (Exception e)
				{

					MessageBox.Show(e.GetLowestMessage(), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

				}

			}
		}

		private void PictureBoxDiscord_Click(object sender, EventArgs e)
		{
			Utils.OpenBrowser("https://discord.gg/xy5TjTa");
		}

		private void PictureBoxUpdates_Click(object sender, EventArgs e)
		{
			Utils.OpenBrowser("https://github.com/SpeedReflect/Binary/tags");
		}

		private void PictureBoxAutoBackups_Click(object sender, EventArgs e)
		{
			Configurations.Default.AutoBackups = !Configurations.Default.AutoBackups;
			Configurations.Default.Save();
			this.PictureBoxAutoBackups.Image = Configurations.Default.AutoBackups
				? Resources.EnableBackups : Resources.DisableBackups;
		}

		private void PictureBoxMaximized_Click(object sender, EventArgs e)
		{
			Configurations.Default.StartMaximized = !Configurations.Default.StartMaximized;
			Configurations.Default.Save();
			this.PictureBoxMaximized.Image = Configurations.Default.StartMaximized
				? Resources.EnableMaximize : Resources.DisableMaximize;
		}

		private void PictureBoxTheme_Click(object sender, EventArgs e)
		{
			Configurations.Default.DarkTheme = !Configurations.Default.DarkTheme;
			Configurations.Default.Save();
			this.ToggleTheme();
			this.PictureBoxTheme.Image = Configurations.Default.DarkTheme
				? Resources.EnableTheme : Resources.DisableTheme;
		}

		private void PictureBoxSoon_Click(object sender, EventArgs e)
		{
			Configurations.Default.SoonFeature = !Configurations.Default.SoonFeature;
			Configurations.Default.Save();
			this.PictureBoxSoon.Image = Configurations.Default.SoonFeature
				? Resources.EnableSoon : Resources.DisableSoon;
		}

		private void LabelBinary_Click(object sender, EventArgs e)
		{
			MessageBox.Show("Binary by MaxHwoy v" + this.ProductVersion, "About", MessageBoxButtons.OK, MessageBoxIcon.Information);
		}
	}
}
